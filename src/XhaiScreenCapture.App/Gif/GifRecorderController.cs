using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Gif;

namespace XhaiScreenCapture.App.Gif;

internal sealed record GifRecordingRequest(
    PixelRect Selection,
    MonitorInfo Monitor,
    int Fps,
    int MaxSeconds,
    int ScalePercent,
    bool IncludeCursor,
    string WindowTitle,
    string AppName,
    string Trigger);

internal sealed record GifRecordingResult(
    GifTimeline Timeline,
    GifRecordingRequest Request,
    string StopReason);

/// <summary>
/// v0.22 GIF 录制控制器：按 gifFps 实时抓取选区屏幕（ScreenCapturer.TryCaptureRegion，可选像素缩放/包含指针），
/// 连续相同帧跳过（延长前一帧时长）；受最长时长、300 帧与约 300MB 内存上限保护并自动停止；
/// 录制期间显示深色 HUD + 选区外侧边框（WDA_EXCLUDEFROMCAPTURE 且在选区外，不进入录制帧）。
/// </summary>
internal sealed class GifRecorderController
{
    private readonly GifRecordingRequest _request;
    private readonly int _outWidth;
    private readonly int _outHeight;
    private readonly GifFrameAccumulator _accumulator;
    private readonly Stopwatch _clock = new();
    private readonly double _frameIntervalMs;
    private double _nextDueMs;
    private DispatcherTimer? _timer;
    private GifRecorderHudWindow? _hud;
    private GifRecorderBorderWindow? _border;
    private bool _active;
    private bool _ending;

    public GifRecorderController(GifRecordingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!AppSettingsBridge.IsValidScale(request.ScalePercent))
        {
            throw new ArgumentOutOfRangeException(nameof(request), "GIF 输出缩放无效。");
        }

        _request = request;
        (_outWidth, _outHeight) = GifRecordingRules.ComputeOutputSize(request.Selection.Width, request.Selection.Height, request.ScalePercent);
        _accumulator = new GifFrameAccumulator(_outWidth, _outHeight);
        _frameIntervalMs = 1000.0 / Math.Max(1, request.Fps);
    }

    public bool IsActive => _active;

    public int OutputWidth => _outWidth;
    public int OutputHeight => _outHeight;

    public event Action<GifRecordingResult>? Completed;
    public event Action<string>? Canceled;

    public void Start()
    {
        if (_active || _ending)
        {
            return;
        }

        _active = true;
        try
        {
            _border = new GifRecorderBorderWindow(_request.Selection, _request.Monitor);
            _border.Show();
            _hud = new GifRecorderHudWindow(_request.Selection, _request.Monitor, () => StopAndSave("button"), () => Cancel("button"));
            _hud.Show();
        }
        catch (Exception ex)
        {
            AppLog.Error("gif hud show failed", ex);
            try
            {
                _border?.Close();
                _hud?.Close();
            }
            catch
            {
                // ignore
            }

            _border = null;
            _hud = null;
        }

        AppLog.Info($"gif record-start trigger={_request.Trigger} selection=({_request.Selection.X},{_request.Selection.Y},{_request.Selection.Width},{_request.Selection.Height}) output={_outWidth}x{_outHeight} fps={_request.Fps} maxSeconds={_request.MaxSeconds} scale={_request.ScalePercent} includeCursor={_request.IncludeCursor} monitor={_request.Monitor.DeviceName}");
        _clock.Restart();
        CaptureAt(0);
        UpdateHud(0);
        _nextDueMs = _frameIntervalMs;
        ScheduleNextTick();
    }

    /// <summary>
    /// 以固定帧间隔网格安排下一帧（一次性 DispatcherTimer）：处理与抓帧耗时不再累加到帧间隔上，
    /// 保证 gifFps=5/10/15 的帧数与时间戳尽量贴近所选帧率。
    /// </summary>
    private void ScheduleNextTick()
    {
        if (!_active || _ending)
        {
            return;
        }

        double now = _clock.Elapsed.TotalMilliseconds;
        while (_nextDueMs <= now + 0.5)
        {
            _nextDueMs += _frameIntervalMs;
        }

        int delayMs = Math.Max(1, (int)Math.Round(_nextDueMs - now));
        var timer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher.CurrentDispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(delayMs),
        };
        timer.Tick += OnTimerTick;
        _timer = timer;
        timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (sender is DispatcherTimer timer)
        {
            timer.Stop();
            timer.Tick -= OnTimerTick;
        }

        if (ReferenceEquals(_timer, sender))
        {
            _timer = null;
        }

        OnTick(sender, e);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (!_active || _ending)
        {
            return;
        }

        double now = _clock.Elapsed.TotalMilliseconds;
        double maxMs = _request.MaxSeconds * 1000.0;
        if (now >= maxMs)
        {
            StopAndSave("max-duration", maxMs);
            return;
        }

        GifAppendOutcome outcome = CaptureAt(now);
        UpdateHud(now);
        if (outcome == GifAppendOutcome.FrameLimitReached)
        {
            StopAndSave("frame-limit", now);
            return;
        }

        if (outcome == GifAppendOutcome.MemoryLimitReached)
        {
            StopAndSave("memory-limit", now);
            return;
        }

        if (_clock.Elapsed.TotalMilliseconds >= maxMs)
        {
            StopAndSave("max-duration", maxMs);
            return;
        }

        _nextDueMs += _frameIntervalMs;
        ScheduleNextTick();
    }

    private GifAppendOutcome CaptureAt(double timestampMs)
    {
        if (!ScreenCapturer.TryCaptureRegion(_request.Selection, _request.IncludeCursor, out byte[] raw))
        {
            AppLog.Info($"gif capture failed timestamp_ms={timestampMs:0}");
            return GifAppendOutcome.Invalid;
        }

        byte[] output = raw;
        if (_outWidth != _request.Selection.Width || _outHeight != _request.Selection.Height)
        {
            output = ResizeBgra(raw, _request.Selection.Width, _request.Selection.Height, _outWidth, _outHeight);
        }

        return _accumulator.Append(output, timestampMs);
    }

    private static byte[] ResizeBgra(byte[] source, int sourceWidth, int sourceHeight, int targetWidth, int targetHeight)
    {
        BitmapSource src = BitmapSource.Create(sourceWidth, sourceHeight, 96, 96, PixelFormats.Bgra32, null, source, sourceWidth * 4);
        var transform = new TransformedBitmap(src, new ScaleTransform(targetWidth / (double)sourceWidth, targetHeight / (double)sourceHeight));
        var converted = new FormatConvertedBitmap(transform, PixelFormats.Bgra32, null, 0);
        byte[] target = new byte[targetWidth * targetHeight * 4];
        converted.CopyPixels(target, targetWidth * 4, 0);
        return target;
    }

    public void StopAndSave(string reason, double? stopMsOverride = null)
    {
        if (_ending)
        {
            return;
        }

        _ending = true;
        _active = false;
        _timer?.Stop();
        _timer = null;
        _clock.Stop();
        double stopMs = stopMsOverride ?? _clock.Elapsed.TotalMilliseconds;
        GifTimeline timeline = _accumulator.Finalize(stopMs);
        CloseWindows();
        AppLog.Info($"gif record-stop reason={reason} frames={timeline.Frames.Count} duplicates={timeline.RawFoldCount} duration_ms={timeline.DurationMs:0} output={_outWidth}x{_outHeight} memory_bytes={_accumulator.MemoryBytes}");
        Completed?.Invoke(new GifRecordingResult(timeline, _request, reason));
    }

    public void Cancel(string reason)
    {
        if (_ending)
        {
            return;
        }

        _ending = true;
        _active = false;
        _timer?.Stop();
        _timer = null;
        _clock.Stop();
        CloseWindows();
        AppLog.Info($"gif record-cancel reason={reason} frames={_accumulator.FrameCount} elapsed_ms={_clock.Elapsed.TotalMilliseconds:0}");
        Canceled?.Invoke(reason);
    }

    private void UpdateHud(double elapsedMs)
    {
        try
        {
            _hud?.UpdateState(elapsedMs, _accumulator.FrameCount, _accumulator.MemoryBytes, _request.MaxSeconds);
        }
        catch (Exception ex)
        {
            AppLog.Error("gif hud update failed", ex);
        }
    }

    private void CloseWindows()
    {
        try
        {
            _hud?.Close();
        }
        catch
        {
            // ignore
        }

        try
        {
            _border?.Close();
        }
        catch
        {
            // ignore
        }

        _hud = null;
        _border = null;
    }
}

/// <summary>避免 App/Gif 层直接引用 Core.Gif 的命名细节（供构造校验）。</summary>
internal static class AppSettingsBridge
{
    public static bool IsValidScale(int scalePercent) => GifRecordingRules.IsValidScalePercent(scalePercent);
}
