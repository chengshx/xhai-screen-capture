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

    private bool _firstFrameReported;
    private bool _saveDialogOpen;

    public CaptureSession(
        MonitorLayout layout,
        IReadOnlyList<FrozenFrame> frames,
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

        Layout = layout;
        _frames = frames;
        _startTimestamp = startTimestamp;
        _onCompleted = onCompleted;
        _onCanceled = onCanceled;
        _notifyError = notifyError;

        for (int i = 0; i < layout.Count; i++)
        {
            _overlays.Add(new OverlayWindow(this, layout.Monitors[i], frames[i]));
        }
    }

    public MonitorLayout Layout { get; }

    public IReadOnlyList<OverlayWindow> Overlays => _overlays;

    /// <summary>已开始收尾（复制、保存或取消），覆盖窗口正在/已经关闭。</summary>
    public bool IsClosing { get; private set; }

    public OverlayWindow? SelectionOwner { get; private set; }

    public OverlayWindow? HoverMonitor { get; private set; }

    public bool IsSaveDialogOpen => _saveDialogOpen;

    /// <summary>显示所有显示器的覆盖窗口，并把输入焦点交给光标所在屏幕。</summary>
    public void Show()
    {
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

        if (e.Key == Key.Escape)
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

        if (e.Key == Key.Enter)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            e.Handled = true;
            CommitCopy(owner);
            return;
        }

        ModifierKeys modifiers = Keyboard.Modifiers;
        bool ctrl = (modifiers & ModifierKeys.Control) != 0;
        bool alt = (modifiers & ModifierKeys.Alt) != 0;
        bool shift = (modifiers & ModifierKeys.Shift) != 0;

        if (ctrl && !alt)
        {
            if (e.Key == Key.Z && !shift)
            {
                e.Handled = true;
                if (!AnyPointerBusy())
                {
                    owner.Undo();
                }

                return;
            }

            if (e.Key == Key.Y || (e.Key == Key.Z && shift))
            {
                e.Handled = true;
                if (!AnyPointerBusy())
                {
                    owner.Redo();
                }

                return;
            }

            if (e.Key == Key.S)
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
        if (!ctrl && !alt && e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            if (AnyPointerBusy())
            {
                return;
            }

            int step = shift ? 10 : 1;
            int dx = e.Key == Key.Left ? -step : e.Key == Key.Right ? step : 0;
            int dy = e.Key == Key.Up ? -step : e.Key == Key.Down ? step : 0;
            e.Handled = true;
            owner.MoveSelectionBy(dx, dy);
        }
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

        string defaultDirectory = CaptureNaming.GetDefaultDirectory();
        try
        {
            Directory.CreateDirectory(defaultDirectory);
        }
        catch (Exception ex)
        {
            AppLog.Error($"创建默认保存目录失败：{defaultDirectory}", ex);
            defaultDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        }

        var dialog = new SaveFileDialog
        {
            Title = "保存截图",
            Filter = "PNG 图片 (*.png)|*.png",
            DefaultExt = ".png",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = CaptureNaming.FormatPngFileName(DateTime.Now),
            InitialDirectory = Directory.Exists(defaultDirectory) ? defaultDirectory : string.Empty,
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
        foreach (OverlayWindow overlay in _overlays)
        {
            overlay.CloseForSession();
        }
    }

    private static double ElapsedMs(long startTimestamp) =>
        (Stopwatch.GetTimestamp() - startTimestamp) * 1000.0 / Stopwatch.Frequency;
}
