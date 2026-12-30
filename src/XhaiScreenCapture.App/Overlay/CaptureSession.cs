using System.Diagnostics;
using XhaiScreenCapture.Core.Ui;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.LongCapture;
using XhaiScreenCapture.App.Ocr;
using XhaiScreenCapture.App.Qr;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Ocr;

namespace XhaiScreenCapture.App.Overlay;

internal enum SessionOutputKind
{
    Copy,
    SavePng,
    Pin,
    LongCopy,
    LongSavePng,
}

internal sealed record SessionResult(
    BitmapSource Image,
    string? SavePath,
    SessionOutputKind Kind = SessionOutputKind.Copy,
    PixelRect OriginRect = default,
    SaveFormat SaveFormat = SaveFormat.Png,
    ImageQuality ImageQuality = ImageQuality.Medium,
    string? WindowTitle = null,
    string? AppName = null);

/// <summary>
/// 一次截图会话：持有全部显示器的覆盖窗口、当前选区归属、键盘快捷键路由、
/// 以及复制/保存/取消的收尾。所有方法都在 WPF UI 线程调用。
/// </summary>
internal sealed class CaptureSession
{
    private readonly List<OverlayWindow> _overlays = new();
    private readonly Action<CaptureSession, SessionResult> _onCompleted;
    private readonly Action<CaptureSession> _onCanceled;
    private readonly Action<string> _notifyError;
    private readonly Action<string> _notifyInfo;
    private readonly bool _gifSelectionMode;
    private readonly Action<PixelRect, string, string>? _onGifRegionSelected;
    private readonly long _startTimestamp;
    private readonly IReadOnlyList<FrozenFrame> _frames;
    private KeyboardFilter? _keyboardFilter;
    private LongCaptureController? _longCapture;

    private bool _firstFrameReported;
    private bool _saveDialogOpen;
    private bool _ocrDialogOpen;
    private bool _qrDialogOpen;
    private bool _autoRedactBusy;
    private bool _displayChangePending;

    public CaptureSession(
        MonitorLayout layout,
        IReadOnlyList<FrozenFrame> frames,
        CaptureOptions options,
        long startTimestamp,
        Action<CaptureSession, SessionResult> onCompleted,
        Action<CaptureSession> onCanceled,
        Action<string> notifyError,
        Action<string>? notifyInfo = null,
        bool gifSelectionMode = false,
        Action<PixelRect, string, string>? onGifRegionSelected = null)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(frames);
        if (layout.Count != frames.Count)
        {
            throw new ArgumentException("显示器数量与冻结帧数量不一致。", nameof(frames));
        }

        ArgumentNullException.ThrowIfNull(options);
        Layout = layout;
        Options = options;
        _frames = frames;
        _startTimestamp = startTimestamp;
        _onCompleted = onCompleted;
        _onCanceled = onCanceled;
        _notifyError = notifyError;
        _notifyInfo = notifyInfo ?? notifyError;
        _gifSelectionMode = gifSelectionMode;
        _onGifRegionSelected = onGifRegionSelected;

        for (int i = 0; i < layout.Count; i++)
        {
            _overlays.Add(new OverlayWindow(this, layout.Monitors[i], frames[i], options));
        }
    }

    public MonitorLayout Layout { get; }

    public bool IsGifSelectionMode => _gifSelectionMode;

    public CaptureOptions Options { get; }

    public IReadOnlyList<OverlayWindow> Overlays => _overlays;

    /// <summary>已开始收尾（复制、保存或取消），覆盖窗口正在/已经关闭。</summary>
    public bool IsClosing { get; private set; }

    public OverlayWindow? SelectionOwner { get; private set; }

    public OverlayWindow? HoverMonitor { get; private set; }

    public bool IsSaveDialogOpen => _saveDialogOpen;

    public bool IsOcrDialogOpen => _ocrDialogOpen;

    public bool IsQrDialogOpen => _qrDialogOpen;

    public bool IsAutoRedactBusy => _autoRedactBusy;

    public bool IsLongCaptureActive => _longCapture is not null;

    public bool IsPolygonEditing => SelectionOwner?.IsPolygonEditing == true;

    /// <summary>显示所有显示器的覆盖窗口，并把输入焦点交给光标所在屏幕。</summary>
    public void Show()
    {
        // 拦截空闲态字母/数字键（C → 取色），避免第三方中文输入法在覆盖层上弹出组字候选窗。
        _keyboardFilter = new KeyboardFilter(FilterKeyboard);
        bool filterInstalled = _keyboardFilter.Install();
        AppLog.Info($"keyboard-filter installed={filterInstalled}");
        if (!filterInstalled)
        {
            _keyboardFilter.Dispose();
            _keyboardFilter = null;
        }

        foreach (OverlayWindow overlay in _overlays)
        {
            overlay.Show();
        }

        foreach (OverlayWindow overlay in _overlays)
        {
            overlay.EnforcePhysicalBounds();
        }

        PixelPoint cursor = NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);
        int index = Layout.FindMonitorIndex(cursor);
        OverlayWindow target = _overlays[index];
        target.ActivateForInput();
        target.ActivateInitialHover();
    }

    public void NotifyContentRendered(OverlayWindow overlay)
    {
        if (_firstFrameReported)
        {
            return;
        }

        _firstFrameReported = true;
        AppLog.Info($"latency first-frame_ms={ElapsedMs(_startTimestamp):0.0} monitor={overlay.Monitor.DeviceName}");
    }

    public void ActivateHover(OverlayWindow window)
    {
        if (SelectionOwner is not null || IsClosing)
        {
            return;
        }

        if (ReferenceEquals(HoverMonitor, window))
        {
            window.RefreshHint();
            return;
        }

        OverlayWindow? previous = HoverMonitor;
        HoverMonitor = window;
        previous?.ClearHover();
        previous?.RefreshHint();
        window.RefreshHint();
    }

    public void SetSelectionOwner(OverlayWindow owner)
    {
        if (IsClosing)
        {
            return;
        }

        OverlayWindow? previousHover = HoverMonitor;
        HoverMonitor = null;
        previousHover?.ClearHover();
        foreach (OverlayWindow overlay in _overlays)
        {
            if (!ReferenceEquals(overlay, owner))
            {
                overlay.ClearHover();
            }
        }

        SelectionOwner = owner;
        owner.OnBecameOwner();
        foreach (OverlayWindow overlay in _overlays)
        {
            overlay.RefreshHint();
        }
    }

    public bool AnyPointerBusy() => _overlays.Any(o => o.IsPointerBusy);

    /// <summary>按 G 或入口提示进入多边形截图模式：无选区时以光标所在屏为目标；已有选区时在同一屏重新开始（清除原选区与标注）。</summary>
    public void StartPolygon(OverlayWindow? requestedOwner = null, string source = "key")
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null || AnyPointerBusy())
        {
            return;
        }

        OverlayWindow? target = requestedOwner ?? SelectionOwner;
        if (target is null)
        {
            PixelPoint cursor = NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);
            target = _overlays[Layout.FindMonitorIndex(cursor)];
        }

        if (target.IsPolygonEditing)
        {
            return;
        }

        bool restarted = target.HasSelection;
        target.BeginPolygonCapture();
        SetSelectionOwner(target);
        target.ActivateForInput();
        target.FocusView();
        AppLog.Info($"polygon start monitor={target.Monitor.DeviceName} source={source} restarted={restarted} hint=\"G 多边形截图\"");
    }

    /// <summary>未闭合时 Esc/右键：取消多边形模式并回到普通覆盖层（不退出截图会话）。</summary>
    public void CancelPolygonEditing(OverlayWindow owner)
    {
        if (IsClosing || !ReferenceEquals(SelectionOwner, owner) || !owner.IsPolygonEditing)
        {
            return;
        }

        owner.EndPolygonCapture();
        SelectionOwner = null;
        HoverMonitor = null;
        AppLog.Info("polygon cancel");
        ActivateHover(owner);
        owner.OnReturnedToNormalOverlay();
        foreach (OverlayWindow overlay in _overlays)
        {
            overlay.RefreshHint();
        }
    }

    public void CancelFromButton(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null || !ReferenceEquals(SelectionOwner, requester) || !requester.HasSelection)
        {
            return;
        }

        AppLog.Info("cancel-button clicked");
        Cancel();
    }


    /// <summary>显示配置变化（WM_DISPLAYCHANGE）：冻结帧与显示器布局已失效，取消本次会话；下次热键重新枚举显示器并截屏。</summary>
    public void NotifyDisplayChanged(string source)
    {
        if (IsClosing || _displayChangePending)
        {
            return;
        }

        _displayChangePending = true;
        AppLog.Info($"event=display-change pending source={source}");
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
        {
            if (!IsClosing)
            {
                AppLog.Info("display-change cancel-session");
                Cancel();
            }
        }), System.Windows.Threading.DispatcherPriority.Input);
    }

    public void CommitPendingTextEdit()
    {
        SelectionOwner?.CommitTextEditIfAny();
    }

    // ------------------------------------------------------------------ 键盘

    public void HandleKey(KeyEventArgs e, OverlayWindow source)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null)
        {
            return;
        }

        OverlayWindow? owner = SelectionOwner;

        // 文字输入中：Enter/Esc/IME/文字撤销全部交给 TextBox 自己处理。
        if (owner is not null && owner.IsEditingText)
        {
            return;
        }

        // 中文输入法激活时（例如系统默认输入法为微软拼音），WPF 会把普通按键报告为 Key.ImeProcessed，
        // 实际按键在 ImeProcessedKey；非文字输入状态下统一归一化，保证 C/Esc/Enter/方向键/快捷键可用。
        Key key = ResolveKey(e);
        ModifierKeys modifiers = Keyboard.Modifiers;
        bool ctrl = (modifiers & ModifierKeys.Control) != 0;
        bool alt = (modifiers & ModifierKeys.Alt) != 0;
        bool shift = (modifiers & ModifierKeys.Shift) != 0;

        if (_gifSelectionMode)
        {
            if (key == Key.Escape)
            {
                if (AnyPointerBusy())
                {
                    return;
                }

                e.Handled = true;
                Cancel();
                return;
            }

            if (owner is null || !owner.HasSelection)
            {
                return;
            }

            if (key == Key.Enter)
            {
                if (AnyPointerBusy())
                {
                    return;
                }

                e.Handled = true;
                CommitGifRegion(owner);
                return;
            }

            if (!ctrl && !alt && key is Key.Left or Key.Right or Key.Up or Key.Down)
            {
                if (AnyPointerBusy())
                {
                    return;
                }

                int step = shift ? 10 : 1;
                int dx = key == Key.Left ? -step : key == Key.Right ? step : 0;
                int dy = key == Key.Up ? -step : key == Key.Down ? step : 0;
                e.Handled = true;
                owner.MoveSelectionBy(dx, dy);
            }

            return;
        }

        // v0.8：G 进入/重新开始多边形截图（无选区时为光标所在屏；已有选区时清除原选区/标注并在原屏重新开始）。
        if (!ctrl && !alt && !shift && key == Key.G)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            StartPolygon(source: "key");
            return;
        }

        // 多边形逐点编辑中：Backspace 撤销上一顶点，Enter 闭合，Esc 取消多边形模式回到普通覆盖层。
        if (owner is not null && owner.IsPolygonEditing)
        {
            if (key == Key.Back)
            {
                if (AnyPointerBusy())
                {
                    return;
                }

                e.Handled = true;
                owner.UndoPolygonVertex();
                return;
            }

            if (key == Key.Enter)
            {
                if (AnyPointerBusy())
                {
                    return;
                }

                e.Handled = true;
                owner.ClosePolygonFromKey();
                return;
            }

            if (key == Key.Escape)
            {
                if (AnyPointerBusy())
                {
                    return;
                }

                e.Handled = true;
                CancelPolygonEditing(owner);
                return;
            }
        }

        // v0.14 选择工具：Enter 重编辑选中文字标注；Delete / Backspace 删除选中标注（进统一撤销栈）。
        if (owner is not null && owner.HasSelectedTextAnnotation && key == Key.Enter)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            owner.EditSelectedText();
            return;
        }

        if (owner is not null && owner.HasSelectedAnnotation && key is Key.Delete or Key.Back)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            owner.DeleteSelectedAnnotation();
            return;
        }

        // 取色：按 C 把当前光标像素色值（冻结帧原图）以 #RRGGBB 复制到剪贴板文本；不退出截图、不产生图片。
        if (!ctrl && !alt && key == Key.C)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            PickColorAtCursor();
            return;
        }

        if (key == Key.Escape)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            Cancel();
            return;
        }

        if (owner is null || !owner.HasSelection)
        {
            return;
        }

        // v0.3 快捷键：L 长截图、P 贴图、O 提取文字（无 Ctrl/Alt 修饰、非拖拽中；文字输入中已在上方提前返回）。
        if (!ctrl && !alt && !shift && !AnyPointerBusy())
        {
            if (key == Key.L)
            {
                e.Handled = true;
                StartLongCapture(owner);
                return;
            }

            if (key == Key.P)
            {
                e.Handled = true;
                PinSelection(owner);
                return;
            }

            if (key == Key.O)
            {
                e.Handled = true;
                ExtractText(owner);
                return;
            }

            if (key == Key.M)
            {
                e.Handled = true;
                AutoRedact(owner);
                return;
            }

            if (key == Key.Q)
            {
                e.Handled = true;
                RecognizeQr(owner);
                return;
            }
        }

        if (key == Key.Enter)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            CommitCopy(owner);
            return;
        }

        if (ctrl && !alt)
        {
            if (key == Key.Z && !shift)
            {
                e.Handled = true;
                if (!AnyPointerBusy())
                {
                    owner.Undo();
                }

                return;
            }

            if (key == Key.Y || (key == Key.Z && shift))
            {
                e.Handled = true;
                if (!AnyPointerBusy())
                {
                    owner.Redo();
                }

                return;
            }

            if (key == Key.S)
            {
                e.Handled = true;
                if (!AnyPointerBusy())
                {
                    RequestSave(owner);
                }

                return;
            }
        }

        // 方向键微移选区：1 物理像素；Shift + 方向键 10 物理像素。
        if (!ctrl && !alt && key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            int step = shift ? 10 : 1;
            int dx = key == Key.Left ? -step : key == Key.Right ? step : 0;
            int dy = key == Key.Up ? -step : key == Key.Down ? step : 0;
            e.Handled = true;
            owner.MoveSelectionBy(dx, dy);
        }
    }

    /// <summary>取色：按光标所在显示器定位覆盖窗口，读取该屏冻结帧原始像素并复制 #RRGGBB 文本。</summary>
    private void PickColorAtCursor()
    {
        PixelPoint cursor = NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);
        int index = Layout.FindMonitorIndex(cursor);
        _overlays[index].PickColorAtCursor(cursor);
    }

    /// <summary>
    /// WH_KEYBOARD_LL 回调（UI 线程）：在覆盖层空闲态、无 Ctrl/Alt/Win 修饰时吞掉字母/数字键，
    /// 其中 C 触发取色；文字输入态与另存为对话框完整放行，保证 IME 与对话框输入正常。
    /// </summary>
    private bool FilterKeyboard(int virtualKey)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy)
        {
            return false;
        }

        bool isLetter = virtualKey is >= 0x41 and <= 0x5A;
        bool isDigit = virtualKey is >= 0x30 and <= 0x39 || virtualKey is >= 0x60 and <= 0x69;

        // 长截图模式：HUD 持有焦点并自行处理 Enter/Esc/Ctrl+S；这里只吞掉无修饰的字母/数字，避免中文输入法在 HUD 上弹候选窗，
        // 带 Ctrl/Alt/Win 的组合键（如 Ctrl+S 保存）必须放行给 HUD。
        if (_longCapture is not null)
        {
            if (IsKeyDown(0x11) || IsKeyDown(0x12) || IsKeyDown(0x5B) || IsKeyDown(0x5C))
            {
                return false;
            }

            return isLetter || isDigit;
        }

        OverlayWindow? owner = SelectionOwner;
        if (owner is not null && owner.IsEditingText)
        {
            return false;
        }

        if (IsKeyDown(0x11) || IsKeyDown(0x12) || IsKeyDown(0x5B) || IsKeyDown(0x5C))
        {
            return false;
        }

        if (_gifSelectionMode)
        {
            return isLetter || isDigit;
        }

        if (virtualKey == 0x43) // C：取色
        {
            if (!AnyPointerBusy())
            {
                PixelPoint cursor = NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);
                int index = Layout.FindMonitorIndex(cursor);
                OverlayWindow target = _overlays[index];
                System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
                {
                    if (!IsClosing && _longCapture is null && !_ocrDialogOpen && !_qrDialogOpen && !_saveDialogOpen && !_autoRedactBusy)
                    {
                        target.PickColorAtCursor(cursor);
                    }
                }), System.Windows.Threading.DispatcherPriority.Input);
            }

            return true;
        }

        if (isLetter)
        {
            if (virtualKey == 0x47) // G：多边形截图（无选区时也可用）
            {
                System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
                {
                    if (!IsClosing && _longCapture is null && !_ocrDialogOpen && !_qrDialogOpen && !_saveDialogOpen && !_autoRedactBusy && !AnyPointerBusy())
                    {
                        OverlayWindow? currentOwner = SelectionOwner;
                        if (currentOwner is null || !currentOwner.IsEditingText)
                        {
                            StartPolygon(source: "hook");
                        }
                    }
                }), System.Windows.Threading.DispatcherPriority.Input);
                return true;
            }

            if (owner is not null && owner.HasSelection && !AnyPointerBusy())
            {
                if (virtualKey == 0x4C) // L：长截图
                {
                    PostOwnerAction(owner, StartLongCapture);
                }
                else if (virtualKey == 0x50) // P：贴图
                {
                    PostOwnerAction(owner, PinSelection);
                }
                else if (virtualKey == 0x4F) // O：提取文字
                {
                    PostOwnerAction(owner, ExtractText);
                }
                else if (virtualKey == 0x4D) // M：自动打码
                {
                    PostOwnerAction(owner, AutoRedact);
                }
                else if (virtualKey == 0x51) // Q：识别二维码/条形码
                {
                    PostOwnerAction(owner, RecognizeQr);
                }
            }

            return true;
        }

        return isDigit;
    }

    private void PostOwnerAction(OverlayWindow owner, Action<OverlayWindow> action)
    {
        System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
        {
            if (!IsClosing && !_saveDialogOpen && !_ocrDialogOpen && !_qrDialogOpen && !_autoRedactBusy && _longCapture is null &&
                ReferenceEquals(SelectionOwner, owner) && owner.HasSelection && !AnyPointerBusy())
            {
                action(owner);
            }
        }), System.Windows.Threading.DispatcherPriority.Input);
    }

    private static bool IsKeyDown(int virtualKey) => (NativeMethods.GetAsyncKeyState(virtualKey) & 0x8000) != 0;

    private static Key ResolveKey(KeyEventArgs e)
    {
        Key key = e.Key;
        if (key == Key.ImeProcessed)
        {
            return e.ImeProcessedKey;
        }

        if (key == Key.System)
        {
            return e.SystemKey;
        }

        if (key == Key.DeadCharProcessed)
        {
            return e.DeadCharProcessedKey;
        }

        return key;
    }

    // ------------------------------------------------------------------ v0.3：长截图 / 贴图 / 提取文字

    internal void HideOverlaysForLongCapture()
    {
        foreach (OverlayWindow overlay in _overlays)
        {
            overlay.SuspendForLongCapture();
        }
    }

    /// <summary>Esc/取消长截图：销毁 HUD 与提示框，恢复冻结覆盖层，选区与标注保持不变。</summary>
    internal void ResumeFromLongCapture(LongCaptureController controller)
    {
        if (!ReferenceEquals(_longCapture, controller))
        {
            return;
        }

        _longCapture = null;
        AppLog.Info("longcapture resume-overlay");
        foreach (OverlayWindow overlay in _overlays)
        {
            if (!ReferenceEquals(overlay, SelectionOwner))
            {
                overlay.ResumeFromLongCapture();
            }
        }

        OverlayWindow? owner = SelectionOwner;
        owner?.ResumeFromLongCapture();
        if (owner is not null)
        {
            owner.ActivateForInput();
            owner.FocusView();
        }
    }

    /// <summary>长截图完成（Enter/完成复制，或 Ctrl+S 保存）：关闭隐藏覆盖层并上报拼接位图。</summary>
    internal void CompleteLongCapture(
        LongCaptureController controller,
        BitmapSource image,
        string? savePath,
        SaveFormat format = SaveFormat.Png,
        ImageQuality quality = ImageQuality.Medium,
        string? windowTitle = null,
        string? appName = null)
    {
        if (IsClosing || !ReferenceEquals(_longCapture, controller))
        {
            return;
        }

        _longCapture = null;
        IsClosing = true;
        PixelRect selection = SelectionOwner?.SelectionGlobal ?? new PixelRect(0, 0, image.PixelWidth, image.PixelHeight);
        SessionOutputKind kind = savePath is null ? SessionOutputKind.LongCopy : SessionOutputKind.LongSavePng;
        AppLog.Info($"session action={(savePath is null ? "long-copy" : "long-save")} selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) output={image.PixelWidth}x{image.PixelHeight} path={(savePath is null ? "<clipboard>" : savePath)} format={SaveFormats.ToSettingsValue(format)} quality={ImageQualities.ToSettingsValue(quality)}");
        CloseOverlays();
        _onCompleted(this, new SessionResult(image, savePath, kind, selection, format, quality, windowTitle, appName));
    }

    /// <summary>工具栏「长截图」或快捷键 L：固定选区进入滚动拼接模式。</summary>
    public void StartLongCapture(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null)
        {
            return;
        }

        if (!ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        if (requester.IsPolygonSelection)
        {
            string notice = Loc.T("长截图仅支持矩形选区；请取消当前多边形或重新框选矩形。");
            AppLog.Info($"longcapture disabled reason=polygon vertices={requester.PolygonVertexCount}");
            requester.ShowOverlayNotice(notice);
            _notifyError(notice);
            return;
        }

        requester.CommitTextEditIfAny();
        LongCaptureController? controller = null;
        try
        {
            controller = new LongCaptureController(this, requester, Options);
            _longCapture = controller;
            controller.Start();
        }
        catch (Exception ex)
        {
            AppLog.Error("start longcapture failed", ex);
            _longCapture = null;
            try
            {
                controller?.Dispose();
            }
            catch (Exception disposeEx)
            {
                AppLog.Error("dispose failed longcapture controller", disposeEx);
            }

            foreach (OverlayWindow overlay in _overlays)
            {
                overlay.ResumeFromLongCapture();
            }

            requester.ActivateForInput();
            requester.FocusView();
            _notifyError(Loc.T("无法开始长截图：") + ex.Message);
        }
    }

    /// <summary>工具栏「贴图」或快捷键 P：合成选区（原图 + 标注）后关闭覆盖层，交给 App 在同位置创建置顶贴图窗口。</summary>
    public void PinSelection(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null)
        {
            return;
        }

        if (!ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        requester.CommitTextEditIfAny();
        BitmapSource image;
        try
        {
            image = requester.ComposeOutput();
        }
        catch (Exception ex)
        {
            AppLog.Error("pin compose failed", ex);
            _notifyError(Loc.T("生成贴图失败：") + ex.Message);
            return;
        }

        PixelRect selection = requester.SelectionGlobal;
        IsClosing = true;
        AppLog.Info($"session action=pin selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) output={image.PixelWidth}x{image.PixelHeight} polygon={(requester.IsPolygonSelection ? requester.PolygonVertexCount : 0)}");
        CloseOverlays();
        _onCompleted(this, new SessionResult(image, null, SessionOutputKind.Pin, selection));
    }

    /// <summary>工具栏「提取文字」或快捷键 O：对选区冻结原图（不含标注）异步 OCR，模态结果面板关闭后覆盖层恢复可操作。</summary>
    public void ExtractText(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null)
        {
            return;
        }

        if (!ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        requester.CommitTextEditIfAny();
        BitmapSource crop;
        try
        {
            crop = requester.CropSelectionOriginalBitmap();
        }
        catch (Exception ex)
        {
            AppLog.Error("ocr crop failed", ex);
            _notifyError(Loc.T("无法准备 OCR 图像：") + ex.Message);
            return;
        }

        PixelRect selection = requester.SelectionGlobal;
        AppLog.Info($"ocr start selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) source={crop.PixelWidth}x{crop.PixelHeight}");
        _ocrDialogOpen = true;
        try
        {
            var window = new OcrResultWindow(crop, Options.OcrLanguage) { Owner = requester };
            window.ShowDialog();
        }
        catch (Exception ex)
        {
            AppLog.Error("ocr dialog failed", ex);
            _notifyError(Loc.T("无法打开文字识别面板：") + ex.Message);
        }
        finally
        {
            _ocrDialogOpen = false;
            if (!IsClosing && ReferenceEquals(SelectionOwner, requester))
            {
                requester.ActivateForInput();
                requester.FocusView();
                AppLog.Info("ocr panel closed overlay-resumed");
            }
        }
    }

    // ------------------------------------------------------------------ v0.16 自动打码

    private static string NoSensitiveMessage => Loc.T("未发现敏感信息（手机号 / 身份证号 / 邮箱 / 银行卡号）");

    /// <summary>
    /// v0.16 自动打码：对选区原图（冻结帧裁剪、不含标注）异步 OCR → 本地正则识别敏感信息 →
    /// 每个命中生成一个区域马赛克（外扩 3 物理像素，使用当前马赛克样式/强度），全部命中作为一步撤销。
    /// </summary>
    public async void AutoRedact(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null)
        {
            return;
        }

        if (!ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        requester.CommitTextEditIfAny();
        BitmapSource crop;
        try
        {
            crop = requester.CropSelectionOriginalBitmap();
        }
        catch (Exception ex)
        {
            AppLog.Error("autoredact crop failed", ex);
            _notifyError(Loc.T("无法准备自动打码图像：") + ex.Message);
            return;
        }

        PixelRect selection = requester.SelectionGlobal;
        _autoRedactBusy = true;
        AppLog.Info($"autoredact start selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) source={crop.PixelWidth}x{crop.PixelHeight}");
        OcrRecognitionResult result;
        try
        {
            result = await OcrService.RecognizeAsync(crop, Options.OcrLanguage);
        }
        catch (Exception ex)
        {
            AppLog.Error("autoredact ocr failed", ex);
            result = OcrRecognitionResult.Failure(Loc.T("OCR 识别失败：") + ex.Message);
        }
        finally
        {
            _autoRedactBusy = false;
        }

        if (IsClosing || !ReferenceEquals(SelectionOwner, requester) || !requester.HasSelection)
        {
            AppLog.Info("autoredact ignored reason=session-closed");
            return;
        }

        if (requester.SelectionGlobal != selection)
        {
            AppLog.Info($"autoredact ignored reason=selection-changed before=({selection.X},{selection.Y},{selection.Width},{selection.Height}) now=({requester.SelectionGlobal.X},{requester.SelectionGlobal.Y},{requester.SelectionGlobal.Width},{requester.SelectionGlobal.Height})");
            requester.ActivateForInput();
            requester.FocusView();
            return;
        }

        if (!result.Success)
        {
            string error = result.ErrorMessage ?? Loc.T("OCR 识别失败");
            AppLog.Info($"autoredact failed reason=ocr-error detail=\"{error}\"");
            _notifyError(Loc.T("自动打码失败：") + error);
            requester.ActivateForInput();
            requester.FocusView();
            return;
        }

        if (result.NoText || result.Lines.Count == 0)
        {
            AppLog.Info($"autoredact none chars={result.Text.Length} lines={result.Lines.Count} reason=no-text");
            _notifyInfo(NoSensitiveMessage);
            requester.ActivateForInput();
            requester.FocusView();
            return;
        }

        var mappedLines = new List<OcrMappedLine>(result.Lines.Count);
        foreach (OcrLineData line in result.Lines)
        {
            OcrMappedLine mapped = BuildMappedLine(line);
            if (!string.IsNullOrWhiteSpace(mapped.Text))
            {
                mappedLines.Add(mapped);
            }
        }

        AutoRedactPlan plan = AutoRedactPlanner.Plan(mappedLines, selection, AutoRedactPlanner.DefaultExpandPx);
        if (plan.Count == 0)
        {
            AppLog.Info($"autoredact none chars={result.Text.Length} lines={mappedLines.Count} language={result.EngineLanguage}");
            _notifyInfo(NoSensitiveMessage);
            requester.ActivateForInput();
            requester.FocusView();
            return;
        }

        requester.ApplyAutoRedact(plan.Regions);
        string summary = plan.FormatSummary();
        string detail = string.Join(",", SensitiveKinds.DisplayOrder
            .Select(kind => (kind, n: plan.Regions.Count(r => r.Kind == kind)))
            .Where(x => x.n > 0)
            .Select(x => $"{SensitiveKinds.ToDisplayName(x.kind)}x{x.n}"));
        AppLog.Info($"autoredact done count={plan.Count} detail=[{detail}] expand={AutoRedactPlanner.DefaultExpandPx}px style={MosaicModes.ToSettingsValue(Options.MosaicStyle)} block={Options.MosaicBlockSize} language={result.EngineLanguage} message=\"{summary}\"");
        _notifyInfo(summary);
        requester.ActivateForInput();
        requester.FocusView();
    }

    // ------------------------------------------------------------------ v0.17 二维码 / 条形码识别

    private static string NoQrMessage => Loc.T("未识别到二维码或条形码");

    /// <summary>
    /// v0.17 识别二维码/条形码：对选区冻结原图（不含标注）用 ZXing.Net 本地解码（不联网）；
    /// 解出 1 条或多条 → 打开风格 A 结果面板（复制/打开链接/复制全部/关闭），关闭后恢复覆盖层；
    /// 未识别到 → 气泡「未识别到二维码或条形码」；失败 → 错误气泡。快捷键 Q 与工具栏「识别二维码 (Q)」共用。
    /// </summary>
    public void RecognizeQr(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null)
        {
            return;
        }

        if (!ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        requester.CommitTextEditIfAny();
        BitmapSource crop;
        try
        {
            crop = requester.CropSelectionOriginalBitmap();
        }
        catch (Exception ex)
        {
            AppLog.Error("qr crop failed", ex);
            _notifyError(Loc.T("无法准备二维码识别图像：") + ex.Message);
            return;
        }

        PixelRect selection = requester.SelectionGlobal;
        AppLog.Info($"qr start selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) source={crop.PixelWidth}x{crop.PixelHeight}");
        QrDecodeResult result = QrDecoderService.Decode(crop);
        if (IsClosing || !ReferenceEquals(SelectionOwner, requester) || !requester.HasSelection)
        {
            AppLog.Info("qr ignored reason=session-closed");
            return;
        }

        if (!result.Success)
        {
            string error = result.ErrorMessage ?? Loc.T("识别二维码/条形码失败");
            AppLog.Info($"qr failed detail=\"{error}\"");
            _notifyError(error);
            requester.ActivateForInput();
            requester.FocusView();
            return;
        }

        if (result.NoCode)
        {
            AppLog.Info($"qr none source={crop.PixelWidth}x{crop.PixelHeight} selection=({selection.X},{selection.Y},{selection.Width},{selection.Height})");
            _notifyInfo(NoQrMessage);
            requester.ActivateForInput();
            requester.FocusView();
            return;
        }

        string joinedPreview = string.Join(" | ", result.Contents.Select(text => text.Replace('\n', ' ').Replace('\r', ' ')));
        if (joinedPreview.Length > 260)
        {
            joinedPreview = joinedPreview[..260] + "…";
        }

        AppLog.Info($"qr found count={result.Contents.Count} formats=[{string.Join(",", result.Formats)}] preview=\"{joinedPreview}\"");
        _qrDialogOpen = true;
        try
        {
            var window = new QrResultWindow(result.Contents, result.Formats) { Owner = requester };
            window.ShowDialog();
        }
        catch (Exception ex)
        {
            AppLog.Error("qr dialog failed", ex);
            _notifyError(Loc.T("无法打开二维码结果面板：") + ex.Message);
        }
        finally
        {
            _qrDialogOpen = false;
            if (!IsClosing && ReferenceEquals(SelectionOwner, requester))
            {
                requester.ActivateForInput();
                requester.FocusView();
                AppLog.Info("qr panel closed overlay-resumed");
            }
        }
    }

    private static OcrMappedLine BuildMappedLine(OcrLineData line)
    {
        OcrRect lineRect = line.LineRect;
        if (line.Words.Count > 0)
        {
            var segments = new OcrSegment[line.Words.Count];
            for (int i = 0; i < line.Words.Count; i++)
            {
                OcrWordData word = line.Words[i];
                segments[i] = new OcrSegment(word.Text, word.Rect);
            }

            IReadOnlyList<OcrMappedWord> words = OcrLineComposer.ComposeWithSpans(segments, out string text);
            if (text.Length > 0)
            {
                if (!AutoRedactPlanner.IsValidRect(lineRect))
                {
                    double minX = double.PositiveInfinity, minY = double.PositiveInfinity, maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
                    foreach (OcrWordData word in line.Words)
                    {
                        if (AutoRedactPlanner.IsValidRect(word.Rect))
                        {
                            minX = Math.Min(minX, word.Rect.X);
                            minY = Math.Min(minY, word.Rect.Y);
                            maxX = Math.Max(maxX, word.Rect.X + word.Rect.Width);
                            maxY = Math.Max(maxY, word.Rect.Y + word.Rect.Height);
                        }
                    }

                    lineRect = double.IsInfinity(minX) ? new OcrRect(0, 0, 0, 0) : new OcrRect(minX, minY, maxX - minX, maxY - minY);
                }

                return new OcrMappedLine(text, words, lineRect);
            }
        }

        // 无词框/无几何信息：使用引擎行文本 + 行框兜底（行框无效时 Planning 会跳过该行）。
        return new OcrMappedLine(line.Text, Array.Empty<OcrMappedWord>(), lineRect);
    }

    // ------------------------------------------------------------------ 输出 / 取消

    /// <summary>v0.22 GIF 选区模式：Enter / 双击确认选区，关闭覆盖层并回调选区（随后由 App 走延时倒计时与录制）。</summary>
    public void CommitGifRegion(OverlayWindow requester)
    {
        if (!_gifSelectionMode || IsClosing || !ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        requester.CommitTextEditIfAny();
        PixelRect selection = requester.SelectionGlobal;
        (string windowTitle, string appName) = requester.GetAssociatedWindowIdentity();
        IsClosing = true;
        AppLog.Info($"session action=gif-region selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) window=\"{windowTitle}\" app=\"{appName}\"");
        CloseOverlays();
        _onGifRegionSelected?.Invoke(selection, windowTitle, appName);
    }

    /// <summary>Enter、双击选区内或“完成”按钮：合成并复制到剪贴板，然后关闭覆盖层。</summary>
    public void CommitCopy(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null || !ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        if (_gifSelectionMode)
        {
            CommitGifRegion(requester);
            return;
        }

        requester.CommitTextEditIfAny();

        BitmapSource image;
        try
        {
            image = requester.ComposeOutput();
        }
        catch (Exception ex)
        {
            AppLog.Error("合成输出失败", ex);
            _notifyError(Loc.T("合成截图失败：") + ex.Message);
            return;
        }

        IsClosing = true;
        (string windowTitle, string appName) = requester.GetAssociatedWindowIdentity();
        AppLog.Info($"session action=copy selection=({requester.SelectionGlobal.X},{requester.SelectionGlobal.Y},{requester.SelectionGlobal.Width},{requester.SelectionGlobal.Height}) output={image.PixelWidth}x{image.PixelHeight} polygon={(requester.IsPolygonSelection ? requester.PolygonVertexCount : 0)} alpha={(requester.IsPolygonSelection ? "transparent" : "opaque")} window=\"{windowTitle}\" app=\"{appName}\"");
        CloseOverlays();
        _onCompleted(this, new SessionResult(image, SavePath: null, SessionOutputKind.Copy, requester.SelectionGlobal, Options.SaveFormat, Options.ImageQuality, windowTitle, appName));
    }

    /// <summary>Ctrl+S 或“保存”按钮：弹出另存为对话框，按当前保存格式/质量保存后关闭覆盖层；取消对话框则继续编辑。</summary>
    public void RequestSave(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || _ocrDialogOpen || _qrDialogOpen || _autoRedactBusy || _longCapture is not null || !ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
        {
            return;
        }

        requester.CommitTextEditIfAny();

        string saveDirectory = CaptureNaming.ResolveSaveDirectory(Options.SaveDirectory);
        try
        {
            Directory.CreateDirectory(saveDirectory);
        }
        catch (Exception ex)
        {
            AppLog.Error($"创建保存目录失败：{saveDirectory}，回退到默认目录", ex);
            saveDirectory = CaptureNaming.GetDefaultDirectory();
            try
            {
                Directory.CreateDirectory(saveDirectory);
            }
            catch (Exception fallbackEx)
            {
                AppLog.Error($"创建默认保存目录失败：{saveDirectory}", fallbackEx);
                saveDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            }
        }

        // v0.18：保存格式/质量来自设置快照；{w}/{h} 取选区（输出）物理像素；{window}/{app} 取关联窗口。
        SaveFormat format = Enum.IsDefined(Options.SaveFormat) ? Options.SaveFormat : SaveFormat.Png;
        ImageQuality quality = Enum.IsDefined(Options.ImageQuality) ? Options.ImageQuality : ImageQuality.Medium;
        PixelRect selection = requester.SelectionGlobal;
        (string windowTitle, string appName) = requester.GetAssociatedWindowIdentity();
        var dialog = new SaveFileDialog
        {
            Title = Loc.T("保存截图"),
            Filter = SaveFormats.GetDialogFilter(format),
            DefaultExt = SaveFormats.GetExtension(format),
            AddExtension = true,
            OverwritePrompt = true,
            FileName = CaptureNaming.FormatFileName(DateTime.Now, CaptureFileType.Screenshot, Options.FileNameTemplate, CaptureNaming.NextSequence(), format, selection.Width, selection.Height, windowTitle, appName),
            InitialDirectory = Directory.Exists(saveDirectory) ? saveDirectory : string.Empty,
            RestoreDirectory = true,
        };

        bool? accepted;
        _saveDialogOpen = true;
        try
        {
            accepted = dialog.ShowDialog(requester);
        }
        catch (Exception ex)
        {
            AppLog.Error("打开保存对话框失败", ex);
            _notifyError(Loc.T("无法打开保存对话框：") + ex.Message);
            accepted = false;
        }
        finally
        {
            _saveDialogOpen = false;
        }

        if (IsClosing)
        {
            return;
        }

        if (accepted != true)
        {
            requester.FocusView();
            return;
        }

        string path = CaptureNaming.EnsureExtension(dialog.FileName, format);
        BitmapSource image;
        try
        {
            image = requester.ComposeOutput();
        }
        catch (Exception ex)
        {
            AppLog.Error("合成输出失败", ex);
            _notifyError(Loc.T("合成截图失败：") + ex.Message);
            requester.FocusView();
            return;
        }

        IsClosing = true;
        AppLog.Info($"session action=save path=\"{path}\" selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) output={image.PixelWidth}x{image.PixelHeight} polygon={(requester.IsPolygonSelection ? requester.PolygonVertexCount : 0)} alpha={(requester.IsPolygonSelection ? "transparent" : "opaque")} format={SaveFormats.ToSettingsValue(format)} quality={ImageQualities.ToSettingsValue(quality)} window=\"{windowTitle}\" app=\"{appName}\"");
        CloseOverlays();
        _onCompleted(this, new SessionResult(image, path, SessionOutputKind.SavePng, selection, format, quality, windowTitle, appName));
    }

    /// <summary>Esc / 右键 / 关闭窗口：不产生任何输出，直接退出。</summary>
    public void Cancel()
    {
        if (IsClosing)
        {
            return;
        }

        IsClosing = true;
        AppLog.Info("session action=cancel");
        CloseOverlays();
        _onCanceled(this);
    }

    private void CloseOverlays()
    {
        if (_longCapture is not null)
        {
            LongCaptureController controller = _longCapture;
            _longCapture = null;
            try
            {
                controller.AbortFromSession();
            }
            catch (Exception ex)
            {
                AppLog.Error("abort longcapture failed", ex);
            }
        }

        if (_keyboardFilter is not null)
        {
            _keyboardFilter.Dispose();
            _keyboardFilter = null;
            AppLog.Info("keyboard-filter removed");
        }

        foreach (OverlayWindow overlay in _overlays)
        {
            overlay.CloseForSession();
        }
    }

    private static double ElapsedMs(long startTimestamp) =>
        (Stopwatch.GetTimestamp() - startTimestamp) * 1000.0 / Stopwatch.Frequency;
}
