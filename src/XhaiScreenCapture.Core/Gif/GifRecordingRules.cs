namespace XhaiScreenCapture.Core.Gif;

/// <summary>v0.22 GIF 动图录制参数合法值、默认值、缩放尺寸、帧合并/时长计算与上限保护（纯逻辑）。</summary>
public static class GifRecordingRules
{
    public const int DefaultFps = 10;
    public const int DefaultMaxSeconds = 30;
    public const int DefaultScalePercent = 100;
    public const int MaxFrames = 300;
    public const long MaxMemoryBytes = 300L * 1024 * 1024;
    public const int MinDelayCentiseconds = 2;

    public static IReadOnlyList<int> FpsOptions { get; } = Array.AsReadOnly(new[] { 5, 10, 15 });
    public static IReadOnlyList<int> MaxSecondsOptions { get; } = Array.AsReadOnly(new[] { 10, 30, 60 });
    public static IReadOnlyList<int> ScalePercentOptions { get; } = Array.AsReadOnly(new[] { 100, 75, 50 });

    public static bool IsValidFps(int fps) => fps is 5 or 10 or 15;
    public static bool IsValidMaxSeconds(int seconds) => seconds is 10 or 30 or 60;
    public static bool IsValidScalePercent(int scalePercent) => scalePercent is 100 or 75 or 50;

    public static int NormalizeFps(int fps) => IsValidFps(fps) ? fps : DefaultFps;
    public static int NormalizeMaxSeconds(int seconds) => IsValidMaxSeconds(seconds) ? seconds : DefaultMaxSeconds;
    public static int NormalizeScalePercent(int scalePercent) => IsValidScalePercent(scalePercent) ? scalePercent : DefaultScalePercent;

    /// <summary>按输出缩放百分比计算整数输出像素尺寸（至少 1px；四舍五入到最近整数）。</summary>
    public static (int Width, int Height) ComputeOutputSize(int sourceWidth, int sourceHeight, int scalePercent)
    {
        if (sourceWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceWidth), "源宽度必须大于 0。");
        }

        if (sourceHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceHeight), "源高度必须大于 0。");
        }

        if (!IsValidScalePercent(scalePercent))
        {
            throw new ArgumentOutOfRangeException(nameof(scalePercent), "输出缩放仅支持 100 / 75 / 50。");
        }

        if (scalePercent == 100)
        {
            return (sourceWidth, sourceHeight);
        }

        int width = Math.Max(1, (int)Math.Round(sourceWidth * (scalePercent / 100.0), MidpointRounding.AwayFromZero));
        int height = Math.Max(1, (int)Math.Round(sourceHeight * (scalePercent / 100.0), MidpointRounding.AwayFromZero));
        return (width, height);
    }

    /// <summary>把实际毫秒时长转为 GIF 厘秒延迟（四舍五入，最小 2cs 以兼容常见播放器）。</summary>
    public static int ToDelayCentiseconds(double durationMs)
    {
        if (double.IsNaN(durationMs) || double.IsInfinity(durationMs) || durationMs <= 0)
        {
            return MinDelayCentiseconds;
        }

        int cs = (int)Math.Round(durationMs / 10.0, MidpointRounding.AwayFromZero);
        return Math.Max(MinDelayCentiseconds, cs);
    }

    /// <summary>录制时长显示：mm:ss.f（十分之一秒）；用于 HUD 与气泡。</summary>
    public static string FormatElapsed(double milliseconds)
    {
        if (double.IsNaN(milliseconds) || double.IsInfinity(milliseconds) || milliseconds < 0)
        {
            milliseconds = 0;
        }

        long totalTenths = (long)Math.Floor(milliseconds / 100.0 + 0.000001);
        long minutes = totalTenths / 600;
        int seconds = (int)((totalTenths / 10) % 60);
        int tenths = (int)(totalTenths % 10);
        return $"{minutes:00}:{seconds:00}.{tenths}";
    }

    /// <summary>字节数简短表示（HUD 用）：B / KB / MB，保留一位小数。</summary>
    public static string FormatBytes(long bytes)
    {
        if (bytes < 0)
        {
            bytes = 0;
        }

        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024L * 1024)
        {
            return $"{bytes / 1024.0:0.0} KB";
        }

        return $"{bytes / (1024.0 * 1024.0):0.0} MB";
    }
}

public enum GifAppendOutcome
{
    Appended,
    Duplicate,
    FrameLimitReached,
    MemoryLimitReached,
    Invalid,
}

/// <summary>合并/去重后的 GIF 帧：Bgra 像素 + 实际厘秒延迟。</summary>
public sealed record GifTimedFrame(byte[] Bgra, int DelayCentiseconds);

/// <summary>录制时间线：帧序列、输出尺寸与实际总时长（毫秒）。</summary>
public sealed record GifTimeline(
    IReadOnlyList<GifTimedFrame> Frames,
    int Width,
    int Height,
    double DurationMs,
    int RawFoldCount);

/// <summary>
/// v0.22 帧缓冲与合并器（纯逻辑）：
/// - 连续相同帧不新增帧，只延长前一帧时长（由后续帧时间戳/停止时间自然体现）；
/// - 最多 300 帧且约 300MB 内存上限，超过返回 FrameLimitReached/MemoryLimitReached 由调用方自动停止；
/// - Finalize 按每帧起始时间戳到下一帧起始时间（或停止时间）计算时长并转厘秒。
/// </summary>
public sealed class GifFrameAccumulator
{
    private sealed record BufferedFrame(byte[] Pixels, double TimestampMs);

    private readonly int _width;
    private readonly int _height;
    private readonly int _maxFrames;
    private readonly long _maxBytes;
    private readonly List<BufferedFrame> _frames = new();
    private long _memoryBytes;

    public GifFrameAccumulator(
        int width,
        int height,
        int maxFrames = GifRecordingRules.MaxFrames,
        long maxBytes = GifRecordingRules.MaxMemoryBytes)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "输出尺寸必须大于 0。");
        }

        _width = width;
        _height = height;
        _maxFrames = Math.Max(1, maxFrames);
        _maxBytes = Math.Max(1, maxBytes);
    }

    public int Width => _width;
    public int Height => _height;
    public int ExpectedBytes => checked(_width * _height * 4);
    public int FrameCount => _frames.Count;
    public int DuplicateCount { get; private set; }
    public long MemoryBytes => _memoryBytes;
    public long MaxMemoryBytes => _maxBytes;
    public int MaxFrames => _maxFrames;
    public double? FirstTimestampMs => _frames.Count == 0 ? null : _frames[0].TimestampMs;
    public double? LastTimestampMs => _frames.Count == 0 ? null : _frames[^1].TimestampMs;

    public GifAppendOutcome Append(byte[]? bgra, double timestampMs)
    {
        if (bgra is null || bgra.Length != ExpectedBytes || double.IsNaN(timestampMs) || double.IsInfinity(timestampMs))
        {
            return GifAppendOutcome.Invalid;
        }

        if (timestampMs < 0)
        {
            timestampMs = 0;
        }

        if (_frames.Count > 0)
        {
            byte[] last = _frames[^1].Pixels;
            if (last.AsSpan().SequenceEqual(bgra))
            {
                DuplicateCount++;
                return GifAppendOutcome.Duplicate;
            }
        }

        if (_frames.Count >= _maxFrames)
        {
            return GifAppendOutcome.FrameLimitReached;
        }

        if (_memoryBytes + bgra.Length > _maxBytes)
        {
            return GifAppendOutcome.MemoryLimitReached;
        }

        _frames.Add(new BufferedFrame(bgra, timestampMs));
        _memoryBytes += bgra.Length;
        return GifAppendOutcome.Appended;
    }

    /// <summary>按停止时间戳结束并生成带厘秒延迟的帧序列；无帧返回空时间线。</summary>
    public GifTimeline Finalize(double stopTimestampMs)
    {
        if (_frames.Count == 0)
        {
            return new GifTimeline(Array.Empty<GifTimedFrame>(), _width, _height, 0, 0);
        }

        if (double.IsNaN(stopTimestampMs) || double.IsInfinity(stopTimestampMs))
        {
            stopTimestampMs = _frames[^1].TimestampMs;
        }

        var timed = new List<GifTimedFrame>(_frames.Count);
        double total = 0;
        for (int i = 0; i < _frames.Count; i++)
        {
            double start = _frames[i].TimestampMs;
            double end = i + 1 < _frames.Count ? _frames[i + 1].TimestampMs : Math.Max(stopTimestampMs, start);
            double duration = Math.Max(0, end - start);
            timed.Add(new GifTimedFrame(_frames[i].Pixels, GifRecordingRules.ToDelayCentiseconds(duration)));
            total += duration;
        }

        return new GifTimeline(timed, _width, _height, total, DuplicateCount);
    }
}
