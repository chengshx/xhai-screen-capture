using System.Diagnostics;
using XhaiScreenCapture.Core.Ui;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.LongCapture;

namespace XhaiScreenCapture.App.LongCapture;

/// <summary>
/// 长截图（滚动拼接）控制器：
/// 1) 固定选区视口，首帧取自冻结帧（进入长截图前屏幕）；随后隐藏冻结覆盖层，显示鼠标穿透的选区提示框与浮动 HUD；
/// 2) 用户在选区内滚动滚轮后（WH_MOUSE_LL 观察），等待画面稳定（连续两次截取一致或达到最大检查次数）再截取新帧；
/// 3) 用 Core ScrollStitcher 求垂直位移并追加；位移 0 忽略、无重叠/达到最大高度则停止自动滚动并提示，保留已验证结果；
/// 4) 可选「自动滚动」定时向选区中心投递向下滚轮，到达末尾/无法继续时自动停止；
/// 5) Enter/「完成」复制、Ctrl+S 按当前保存格式另存、Esc/「取消」丢弃并恢复覆盖层继续编辑。
/// 所有新帧由 RegionCapturer 以 SRCCOPY（不含分层窗口）截取，HUD 与提示框不会进入成品。
/// </summary>
internal sealed class LongCaptureController : IDisposable
{
    private static readonly TimeSpan InitialSettleDelay = TimeSpan.FromMilliseconds(280);
    private static readonly TimeSpan StabilityCheckInterval = TimeSpan.FromMilliseconds(130);
    private static readonly TimeSpan AutoTickInterval = TimeSpan.FromMilliseconds(720);
    private static readonly TimeSpan AutoFirstTickDelay = TimeSpan.FromMilliseconds(220);
    private const int MaxStabilityChecks = 12;

    private readonly CaptureSession _session;
    private readonly OverlayWindow _owner;
    private readonly CaptureOptions _options;
    private readonly PixelRect _selection;
    private readonly MonitorInfo _monitor;
    private readonly ScrollStitcher _stitcher;
    private readonly LongCaptureFrameWindow _frameWindow;
    private readonly LongCaptureHudWindow _hud;
    private readonly MouseWheelMonitor _wheelMonitor;
    private readonly DispatcherTimer _settleTimer;
    private readonly DispatcherTimer _autoTimer;
    private readonly long _startTimestamp;

    private bool _active;
    private bool _closed;
    private bool _busy;
    private bool _autoEnabled;
    private bool _saveDialogOpen;
    private int _wheelGeneration;
    private int _stabilityChecks;
    private byte[]? _pendingFrame;
    private int _autoWheelNotches = 2;
    private int _autoTickCount;
    private int _appendedFrames;

    public LongCaptureController(CaptureSession session, OverlayWindow owner, CaptureOptions options)
    {
        _session = session;
        _owner = owner;
        _options = options;
        _selection = owner.SelectionGlobal;
        _monitor = owner.Monitor;

        // 首帧：进入长截图模式时屏幕上冻结的原图（不含任何标注或覆盖层 UI）。
        byte[] firstFrame = owner.Frame.CopyRegionBgra(_selection);
        _stitcher = new ScrollStitcher(firstFrame, _selection.Width, _selection.Height);
        _frameWindow = new LongCaptureFrameWindow(_selection, _monitor);
        _hud = new LongCaptureHudWindow(this, _selection, _monitor);
        _wheelMonitor = new MouseWheelMonitor(OnGlobalWheel);

        Dispatcher dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        _settleTimer = new DispatcherTimer(DispatcherPriority.Input, dispatcher) { Interval = InitialSettleDelay };
        _settleTimer.Tick += OnSettleTick;
        _autoTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = AutoTickInterval };
        _autoTimer.Tick += OnAutoTick;
        _startTimestamp = Stopwatch.GetTimestamp();
    }

    public PixelRect Selection => _selection;

    public void Start()
    {
        _active = true;
        try
        {
            _session.HideOverlaysForLongCapture();
            _frameWindow.Show();
            _hud.SetHeader(_selection.Width, _selection.Height, _stitcher.TotalHeight);
            _hud.SetAuto(false);
            _hud.SetStatus(Loc.T("首帧已截取。滚动选区内的页面，内容稳定后自动拼接；Enter 完成，Esc 取消。"), HudTone.Info);
            _hud.Show();
            _hud.ActivateAndFocus();

            bool wheelHook = _wheelMonitor.Install();
            if (!wheelHook)
            {
                AppLog.Error("longcapture wheel-hook install failed; auto-scroll still available");
                _hud.SetStatus(Loc.T("鼠标滚轮监听不可用，可使用“自动滚动”；Enter 完成，Esc 取消。"), HudTone.Warn);
            }

            AppLog.Info($"longcapture start selection=({_selection.X},{_selection.Y},{_selection.Width},{_selection.Height}) viewport={_selection.Width}x{_selection.Height} maxHeight={_stitcher.MaxAllowedHeight} monitor={_monitor.DeviceName} wheelHook={wheelHook}");
        }
        catch
        {
            CloseInternal();
            throw;
        }
    }

    // ------------------------------------------------------------------ 滚动输入与自动滚动

    private void OnGlobalWheel(PixelPoint point, int delta)
    {
        if (!_active || _closed || _saveDialogOpen || delta == 0)
        {
            return;
        }

        // 只有光标位于固定选区视口内的滚轮才触发新帧截取。
        if (!_selection.Contains(point))
        {
            return;
        }

        NoteScrollActivity("wheel");
    }

    /// <summary>HUD 自己收到滚轮（通常只在系统关闭“悬停滚动非活动窗口”时发生）：转发给光标下的页面并触发截帧。</summary>
    public bool HandleHudWheel(int delta)
    {
        if (!_active || _closed || _saveDialogOpen || delta == 0)
        {
            return true;
        }

        PixelPoint cursor = GetCursorGlobal();
        if (!_selection.Contains(cursor) || _hud.BoundsPhysical.Contains(cursor))
        {
            return true; // 光标在 HUD 上/选区外：吞掉滚轮，不滚动页面
        }

        WheelSender.PostWheelAtPoint(cursor, delta > 0 ? 1 : -1);
        NoteScrollActivity("hud-forward");
        return true;
    }

    private void NoteScrollActivity(string source)
    {
        if (!_active || _closed || _saveDialogOpen)
        {
            return;
        }

        if (_stitcher.TotalHeight >= _stitcher.MaxAllowedHeight)
        {
            StopAuto("max-height");
            _hud.SetStatus(Loc.F($"已达到最大高度/内存上限（{_stitcher.MaxAllowedHeight}px），无法继续拼接；请按 Enter 完成或 Esc 取消。"), HudTone.Warn);
            return;
        }

        _wheelGeneration++;
        _stabilityChecks = 0;
        _pendingFrame = null;
        _busy = true;
        _settleTimer.Stop();
        _settleTimer.Interval = InitialSettleDelay;
        _settleTimer.Start();
        _hud.SetStatus(source == "auto" ? Loc.T("自动滚动：等待画面稳定…") : Loc.T("检测到滚动：等待画面稳定后截取新帧…"), HudTone.Info);
        AppLog.Info($"longcapture activity source={source} total={_stitcher.TotalHeight} auto={_autoEnabled}");
    }

    public void ToggleAutoScroll()
    {
        if (!_active || _closed || _saveDialogOpen)
        {
            return;
        }

        if (_autoEnabled)
        {
            StopAuto("user");
            _hud.SetStatus(Loc.T("已停止自动滚动。可手动滚动选区内的页面，或按 Enter 完成。"), HudTone.Info);
            return;
        }

        if (_stitcher.TotalHeight >= _stitcher.MaxAllowedHeight)
        {
            _hud.SetStatus(Loc.F($"已达到最大高度/内存上限（{_stitcher.MaxAllowedHeight}px），无法继续拼接。"), HudTone.Warn);
            return;
        }

        _autoEnabled = true;
        _autoTickCount = 0;
        _autoWheelNotches = _selection.Height >= 700 ? 3 : 2;
        _autoTimer.Interval = AutoFirstTickDelay;
        _autoTimer.Start();
        _hud.SetAuto(true);
        _hud.SetStatus(Loc.T("自动滚动已开启：每隔约 0.7 秒向下滚动一次并等待画面稳定后拼接；再次点击“停止滚动”或 Esc 取消。"), HudTone.Info);
        AppLog.Info($"longcapture auto=on notches={_autoWheelNotches}");
    }

    private void StopAuto(string reason)
    {
        if (!_autoEnabled)
        {
            return;
        }

        _autoEnabled = false;
        _autoTimer.Stop();
        if (!_closed)
        {
            _hud.SetAuto(false);
        }

        AppLog.Info($"longcapture auto=off reason={reason} ticks={_autoTickCount}");
    }

    private void OnAutoTick(object? sender, EventArgs e)
    {
        if (!_active || _closed || !_autoEnabled || _saveDialogOpen)
        {
            return;
        }

        if (_busy)
        {
            return; // 仍在等待画面稳定/拼接上一帧
        }

        if (_stitcher.TotalHeight >= _stitcher.MaxAllowedHeight)
        {
            StopAuto("max-height");
            _hud.SetStatus(Loc.F($"已达到最大高度/内存上限（{_stitcher.MaxAllowedHeight}px），已停止自动滚动；按 Enter 完成当前结果。"), HudTone.Warn);
            return;
        }

        _autoTimer.Interval = AutoTickInterval;
        PixelPoint point = GetAutoScrollPoint();
        bool posted = WheelSender.PostWheelAtPoint(point, _autoWheelNotches);
        _autoTickCount++;
        AppLog.Info($"longcapture auto-tick n={_autoTickCount} point=({point.X},{point.Y}) notches={_autoWheelNotches} posted={posted}");
        if (!posted)
        {
            StopAuto("post-failed");
            _hud.SetStatus(Loc.T("自动滚动发送滚轮事件失败（选区中心没有可滚动窗口），请手动滚动或按 Enter 完成。"), HudTone.Warn);
            return;
        }

        NoteScrollActivity("auto");
    }

    private PixelPoint GetAutoScrollPoint()
    {
        PixelRect sel = _selection;
        PixelRect hud = _hud.BoundsPhysical;
        (double Fx, double Fy)[] candidates =
        {
            (0.5, 0.5),
            (0.5, 0.3),
            (0.5, 0.7),
            (0.3, 0.4),
            (0.7, 0.4),
        };

        foreach ((double fx, double fy) in candidates)
        {
            var point = new PixelPoint(sel.X + (int)(sel.Width * fx), sel.Y + (int)(sel.Height * fy));
            if (sel.Contains(point) && !hud.Contains(point))
            {
                return point;
            }
        }

        return new PixelPoint(sel.X + sel.Width / 2, sel.Y + sel.Height / 2);
    }

    // ------------------------------------------------------------------ 稳定性检查与新帧拼接

    private void OnSettleTick(object? sender, EventArgs e)
    {
        _settleTimer.Stop();
        if (!_active || _closed || _saveDialogOpen)
        {
            return;
        }

        byte[]? frame = CaptureFrameExcludingHud();
        if (frame is null)
        {
            _busy = false;
            _pendingFrame = null;
            StopAuto("capture-failed");
            _hud.SetStatus(Loc.T("截取画面失败，已停止自动滚动；可重新滚动页面重试，或按 Enter 完成当前结果。"), HudTone.Error);
            AppLog.Error("longcapture capture-region failed");
            return;
        }

        if (_pendingFrame is null)
        {
            _pendingFrame = frame;
            _settleTimer.Interval = StabilityCheckInterval;
            _settleTimer.Start();
            return;
        }

        bool stable = ScrollStitcher.AreFramesNearlyEqual(_pendingFrame, frame, _selection.Width, _selection.Height);
        if (stable)
        {
            _pendingFrame = null;
            _busy = false;
            TryAppendFrame(frame);
            return;
        }

        _pendingFrame = frame;
        _stabilityChecks++;
        if (_stabilityChecks >= MaxStabilityChecks)
        {
            _pendingFrame = null;
            _busy = false;
            _hud.SetStatus(Loc.T("画面持续变化，按当前帧尝试拼接…"), HudTone.Info);
            AppLog.Info($"longcapture stability max-checks={MaxStabilityChecks} fallback-append");
            TryAppendFrame(frame);
            return;
        }

        _hud.SetStatus(Loc.T("等待画面稳定…"), HudTone.Info);
        _settleTimer.Interval = StabilityCheckInterval;
        _settleTimer.Start();
    }

    /// <summary>
    /// 截取视口新帧。提示框的边框/遮罩全部画在选区外；仅当 HUD 与选区有重叠（通常只在选区几乎铺满屏幕时）
    /// 才临时隐藏 HUD 再截取，避免分层窗口被屏幕 BitBlt 合成进画面。
    /// </summary>
    private byte[]? CaptureFrameExcludingHud()
    {
        bool hideHud = !_hud.BoundsPhysical.Intersect(_selection).IsEmpty;
        if (hideHud)
        {
            _hud.HideTemporarilyForCapture();
        }

        try
        {
            return RegionCapturer.CaptureBgra(_selection);
        }
        finally
        {
            if (hideHud && !_closed)
            {
                _hud.ShowAfterCapture();
                _hud.ActivateAndFocus();
            }
        }
    }

    private void TryAppendFrame(byte[] frame)
    {
        StitchOutcome outcome;
        try
        {
            outcome = _stitcher.TryAppend(frame);
        }
        catch (Exception ex)
        {
            AppLog.Error("longcapture append failed", ex);
            StopAuto("append-exception");
            _hud.SetStatus(Loc.T("拼接失败：") + ex.Message + Loc.T("；可继续滚动重试，或按 Enter 完成当前结果。"), HudTone.Error);
            return;
        }

        if (outcome.IsAppended)
        {
            _appendedFrames++;
        }

        _hud.SetHeader(_selection.Width, _selection.Height, _stitcher.TotalHeight);
        AppLog.Info($"longcapture frame outcome={outcome.Status} offset={outcome.Offset} total={outcome.TotalHeight} frames={_appendedFrames} auto={_autoEnabled} msg=\"{outcome.Message}\"");

        switch (outcome.Status)
        {
            case StitchStatus.Appended:
                _hud.SetStatus(Loc.F($"{outcome.Message}。继续滚动页面，或按 Enter 完成 / Ctrl+S 保存 / Esc 取消。"), HudTone.Info);
                break;
            case StitchStatus.Duplicate:
                StopAuto("duplicate");
                _hud.SetStatus(Loc.F($"{outcome.Message}。按 Enter 完成，Esc 取消。"), HudTone.Warn);
                break;
            case StitchStatus.NoOverlap:
                StopAuto("no-overlap");
                _hud.SetStatus(Loc.T("未找到重叠区域（滚动过快、画面变化过大或已到末尾），已保留当前结果；可放慢滚动继续，或按 Enter 完成。"), HudTone.Warn);
                break;
            case StitchStatus.MaxHeightReached:
                StopAuto("max-height");
                _hud.SetStatus(Loc.F($"{outcome.Message}。按 Enter 完成当前结果，Esc 取消。"), HudTone.Warn);
                break;
            default:
                StopAuto("invalid-frame");
                _hud.SetStatus(outcome.Message + "。", HudTone.Error);
                break;
        }
    }

    // ------------------------------------------------------------------ 键盘 / 完成 / 保存 / 取消

    public void HandleHudKey(KeyEventArgs e)
    {
        if (!_active || _closed || _saveDialogOpen)
        {
            return;
        }

        Key key = e.Key;
        if (key == Key.ImeProcessed)
        {
            key = e.ImeProcessedKey;
        }
        else if (key == Key.System)
        {
            key = e.SystemKey;
        }

        if (key == Key.Escape)
        {
            e.Handled = true;
            CancelLongCapture();
            return;
        }

        if (key == Key.Enter)
        {
            e.Handled = true;
            CompleteCopy();
            return;
        }

        if (key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            e.Handled = true;
            RequestSave();
        }
    }

    private BitmapSource BuildResultBitmap()
    {
        byte[] pixels = _stitcher.SnapshotBgra();
        BitmapSource image = BitmapSource.Create(_stitcher.Width, _stitcher.TotalHeight, 96, 96, PixelFormats.Bgr32, null, pixels, _stitcher.Width * 4);
        image.Freeze();
        return image;
    }

    /// <summary>Enter /「完成」：生成拼接位图并交给会话复制到剪贴板，关闭覆盖层。</summary>
    public void CompleteCopy()
    {
        if (!_active || _closed || _saveDialogOpen)
        {
            return;
        }

        StopAuto("complete");
        BitmapSource image;
        try
        {
            image = BuildResultBitmap();
        }
        catch (Exception ex)
        {
            AppLog.Error("longcapture build result failed", ex);
            _hud.SetStatus(Loc.T("生成拼接结果失败：") + ex.Message, HudTone.Error);
            return;
        }

        double elapsed = ElapsedMs();
        AppLog.Info($"longcapture complete mode=copy width={image.PixelWidth} height={image.PixelHeight} viewport={_selection.Width}x{_selection.Height} frames={_appendedFrames} autoTicks={_autoTickCount} elapsed_ms={elapsed:0.0}");
        (string windowTitle, string appName) = _owner.GetAssociatedWindowIdentity();
        CloseInternal();
        _session.CompleteLongCapture(this, image, savePath: null, _options.SaveFormat, _options.ImageQuality, windowTitle, appName);
    }

    /// <summary>Ctrl+S /「保存」：按当前保存格式/质量另存（默认目录/文件名模板与普通截图一致，扩展名随格式）。</summary>
    public void RequestSave()
    {
        if (!_active || _closed || _saveDialogOpen)
        {
            return;
        }

        bool wasAuto = _autoEnabled;
        _saveDialogOpen = true;
        _autoTimer.Stop();
        string? savedPath = null;
        BitmapSource? image = null;
        try
        {
            string directory = ResolveSaveDirectory();
            SaveFormat format = Enum.IsDefined(_options.SaveFormat) ? _options.SaveFormat : SaveFormat.Png;
            ImageQuality quality = Enum.IsDefined(_options.ImageQuality) ? _options.ImageQuality : ImageQuality.Medium;
            int resultWidth = _stitcher.Width;
            int resultHeight = _stitcher.TotalHeight;
            (string windowTitle, string appName) = _owner.GetAssociatedWindowIdentity();
            var dialog = new SaveFileDialog
            {
                Title = Loc.T("保存长截图"),
                Filter = SaveFormats.GetDialogFilter(format),
                DefaultExt = SaveFormats.GetExtension(format),
                AddExtension = true,
                OverwritePrompt = true,
                FileName = CaptureNaming.FormatFileName(DateTime.Now, CaptureFileType.LongScreenshot, _options.FileNameTemplate, CaptureNaming.NextSequence(), format, resultWidth, resultHeight, windowTitle, appName),
                InitialDirectory = Directory.Exists(directory) ? directory : string.Empty,
                RestoreDirectory = true,
            };

            bool? accepted = dialog.ShowDialog(_hud);
            _saveDialogOpen = false;
            if (accepted != true)
            {
                if (wasAuto && _active && !_closed)
                {
                    _autoTimer.Interval = AutoFirstTickDelay;
                    _autoTimer.Start();
                }

                _hud.SetStatus(Loc.T("已取消保存。可继续滚动页面，或按 Enter 完成。"), HudTone.Info);
                _hud.ActivateAndFocus();
                return;
            }

            savedPath = CaptureNaming.EnsureExtension(dialog.FileName, format);
            image = BuildResultBitmap();
        }
        catch (Exception ex)
        {
            _saveDialogOpen = false;
            AppLog.Error("longcapture save dialog failed", ex);
            if (!_closed)
            {
                _hud.SetStatus(Loc.T("保存失败：") + ex.Message, HudTone.Error);
                _hud.ActivateAndFocus();
            }

            return;
        }

        if (image is null || savedPath is null)
        {
            return;
        }

        StopAuto("save");
        double elapsed = ElapsedMs();
        SaveFormat saveFormat = Enum.IsDefined(_options.SaveFormat) ? _options.SaveFormat : SaveFormat.Png;
        ImageQuality saveQuality = Enum.IsDefined(_options.ImageQuality) ? _options.ImageQuality : ImageQuality.Medium;
        (string saveWindowTitle, string saveAppName) = _owner.GetAssociatedWindowIdentity();
        AppLog.Info($"longcapture complete mode=save width={image.PixelWidth} height={image.PixelHeight} viewport={_selection.Width}x{_selection.Height} frames={_appendedFrames} autoTicks={_autoTickCount} elapsed_ms={elapsed:0.0} path=\"{savedPath}\" format={SaveFormats.ToSettingsValue(saveFormat)} quality={ImageQualities.ToSettingsValue(saveQuality)} window=\"{saveWindowTitle}\" app=\"{saveAppName}\"");
        CloseInternal();
        _session.CompleteLongCapture(this, image, savedPath, saveFormat, saveQuality, saveWindowTitle, saveAppName);
    }

    /// <summary>Esc /「取消」：丢弃拼接结果，关闭 HUD/提示框，恢复冻结覆盖层（选区与标注保持不变）。</summary>
    public void CancelLongCapture()
    {
        if (!_active || _closed)
        {
            return;
        }

        AppLog.Info($"longcapture cancel total={_stitcher.TotalHeight} frames={_appendedFrames} autoTicks={_autoTickCount} elapsed_ms={ElapsedMs():0.0}");
        CloseInternal();
        _session.ResumeFromLongCapture(this);
    }

    /// <summary>会话被其它原因结束（退出、显示配置变化、外部取消）时清理窗口与钩子，不再回调会话。</summary>
    public void AbortFromSession()
    {
        if (_closed)
        {
            return;
        }

        AppLog.Info("longcapture abort");
        CloseInternal();
    }

    private string ResolveSaveDirectory()
    {
        string directory = CaptureNaming.ResolveSaveDirectory(_options.SaveDirectory);
        try
        {
            Directory.CreateDirectory(directory);
            return directory;
        }
        catch (Exception ex)
        {
            AppLog.Error($"创建长截图保存目录失败：{directory}，回退默认目录", ex);
            directory = CaptureNaming.GetDefaultDirectory();
            try
            {
                Directory.CreateDirectory(directory);
            }
            catch (Exception fallbackEx)
            {
                AppLog.Error($"创建默认长截图保存目录失败：{directory}", fallbackEx);
                directory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            }

            return directory;
        }
    }

    private void CloseInternal()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        _active = false;
        _saveDialogOpen = false;
        _autoEnabled = false;
        _settleTimer.Stop();
        _autoTimer.Stop();
        _pendingFrame = null;
        _wheelMonitor.Dispose();
        try
        {
            _hud.CloseFromController();
        }
        catch (Exception ex)
        {
            AppLog.Error("close longcapture hud failed", ex);
        }

        try
        {
            _frameWindow.Close();
        }
        catch (Exception ex)
        {
            AppLog.Error("close longcapture frame failed", ex);
        }
    }

    public void Dispose() => CloseInternal();

    private double ElapsedMs() => (Stopwatch.GetTimestamp() - _startTimestamp) * 1000.0 / Stopwatch.Frequency;

    private static PixelPoint GetCursorGlobal() =>
        NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);
}
