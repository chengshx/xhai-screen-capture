using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Overlay;

internal sealed record SessionResult(BitmapSource Image, string? SavePath);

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
    private readonly long _startTimestamp;
    private readonly IReadOnlyList<FrozenFrame> _frames;
    private KeyboardFilter? _keyboardFilter;

    private bool _firstFrameReported;
    private bool _saveDialogOpen;
    private bool _displayChangePending;

    public CaptureSession(
        MonitorLayout layout,
        IReadOnlyList<FrozenFrame> frames,
        CaptureOptions options,
        long startTimestamp,
        Action<CaptureSession, SessionResult> onCompleted,
        Action<CaptureSession> onCanceled,
        Action<string> notifyError)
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

        for (int i = 0; i < layout.Count; i++)
        {
            _overlays.Add(new OverlayWindow(this, layout.Monitors[i], frames[i], options));
        }
    }

    public MonitorLayout Layout { get; }

    public CaptureOptions Options { get; }

    public IReadOnlyList<OverlayWindow> Overlays => _overlays;

    /// <summary>已开始收尾（复制、保存或取消），覆盖窗口正在/已经关闭。</summary>
    public bool IsClosing { get; private set; }

    public OverlayWindow? SelectionOwner { get; private set; }

    public OverlayWindow? HoverMonitor { get; private set; }

    public bool IsSaveDialogOpen => _saveDialogOpen;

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
            return;
        }

        OverlayWindow? previous = HoverMonitor;
        HoverMonitor = window;
        previous?.ClearHover();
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
    }

    public bool AnyPointerBusy() => _overlays.Any(o => o.IsPointerBusy);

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
        if (IsClosing || _saveDialogOpen)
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
        if (IsClosing || _saveDialogOpen)
        {
            return false;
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

        bool isLetter = virtualKey is >= 0x41 and <= 0x5A;
        bool isDigit = virtualKey is >= 0x30 and <= 0x39 || virtualKey is >= 0x60 and <= 0x69;
        if (virtualKey == 0x43) // C
        {
            if (!AnyPointerBusy())
            {
                PixelPoint cursor = NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);
                int index = Layout.FindMonitorIndex(cursor);
                OverlayWindow target = _overlays[index];
                System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
                {
                    if (!IsClosing)
                    {
                        target.PickColorAtCursor(cursor);
                    }
                }), System.Windows.Threading.DispatcherPriority.Input);
            }

            return true;
        }

        return isLetter || isDigit;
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

    // ------------------------------------------------------------------ 输出 / 取消

    /// <summary>Enter、双击选区内或“完成”按钮：合成并复制到剪贴板，然后关闭覆盖层。</summary>
    public void CommitCopy(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || !ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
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
            AppLog.Error("合成输出失败", ex);
            _notifyError("合成截图失败：" + ex.Message);
            return;
        }

        IsClosing = true;
        AppLog.Info($"session action=copy selection=({requester.SelectionGlobal.X},{requester.SelectionGlobal.Y},{requester.SelectionGlobal.Width},{requester.SelectionGlobal.Height}) output={image.PixelWidth}x{image.PixelHeight}");
        CloseOverlays();
        _onCompleted(this, new SessionResult(image, SavePath: null));
    }

    /// <summary>Ctrl+S 或“保存”按钮：弹出另存为对话框，保存 PNG 后关闭覆盖层；取消对话框则继续编辑。</summary>
    public void RequestSave(OverlayWindow requester)
    {
        if (IsClosing || _saveDialogOpen || !ReferenceEquals(requester, SelectionOwner) || !requester.HasSelection)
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

        var dialog = new SaveFileDialog
        {
            Title = "保存截图",
            Filter = "PNG 图片 (*.png)|*.png",
            DefaultExt = ".png",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = CaptureNaming.FormatPngFileName(DateTime.Now),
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
            _notifyError("无法打开保存对话框：" + ex.Message);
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

        string path = CaptureNaming.EnsurePngExtension(dialog.FileName);
        BitmapSource image;
        try
        {
            image = requester.ComposeOutput();
        }
        catch (Exception ex)
        {
            AppLog.Error("合成输出失败", ex);
            _notifyError("合成截图失败：" + ex.Message);
            requester.FocusView();
            return;
        }

        IsClosing = true;
        AppLog.Info($"session action=save path=\"{path}\" selection=({requester.SelectionGlobal.X},{requester.SelectionGlobal.Y},{requester.SelectionGlobal.Width},{requester.SelectionGlobal.Height}) output={image.PixelWidth}x{image.PixelHeight}");
        CloseOverlays();
        _onCompleted(this, new SessionResult(image, path));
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
