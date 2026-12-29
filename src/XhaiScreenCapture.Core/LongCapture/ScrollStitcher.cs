using System.Runtime.InteropServices;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.LongCapture;

/// <summary>长截图拼接的可调参数。行/列跳过值表示忽略视口边缘（固定页头、页脚、滚动条）。</summary>
public sealed record ScrollStitchOptions
{
    public const int DefaultMaxHeightPx = 30000;
    public const long DefaultMaxBytes = 192L * 1024 * 1024;

    /// <summary>成品最大高度（物理像素），默认 30000。</summary>
    public int MaxHeightPx { get; init; } = DefaultMaxHeightPx;

    /// <summary>成品像素缓冲上限（内存控制），默认 192 MiB；与 MaxHeightPx 同时生效，先到者为准。</summary>
    public long MaxBytes { get; init; } = DefaultMaxBytes;

    /// <summary>参与匹配的最少重叠行数；null 表示按视口高度自动取值。</summary>
    public int? MinOverlapRows { get; init; }

    /// <summary>忽略视口顶部固定行的行数（如粘性页头）；null 表示自动取值。</summary>
    public int? TopSkipRows { get; init; }

    /// <summary>忽略视口底部固定行的行数（如固定页脚）；null 表示自动取值。</summary>
    public int? BottomSkipRows { get; init; }

    /// <summary>忽略左右两侧的列数（如滚动条、窗口边框）；null 表示按视口宽度自动取值。</summary>
    public int? SideMarginColumns { get; init; }

    /// <summary>参与匹配的采样列数（均匀分布，多列匹配）。</summary>
    public int SampleColumns { get; init; } = 24;

    /// <summary>像素“相近”的阈值：|ΔB|+|ΔG|+|ΔR| 之和不超过该值。</summary>
    public int PixelToleranceSum { get; init; } = 28;

    /// <summary>可接受的最低匹配比例（0–1）。</summary>
    public double MinMatchRatio { get; init; } = 0.90;
}

public enum StitchStatus
{
    Appended,
    Duplicate,
    NoOverlap,
    MaxHeightReached,
    InvalidFrame,
}

/// <summary>一次 TryAppend 的结果；Offset 为本次识别出的垂直位移（Duplicate 时为 0）。</summary>
public readonly record struct StitchOutcome(StitchStatus Status, int Offset, int TotalHeight, string Message)
{
    public bool IsAppended => Status == StitchStatus.Appended;
}

/// <summary>
/// 长截图拼接（纯逻辑，BGRA32 紧密排列，每像素 B,G,R,A，忽略 Alpha）。
/// - 通过多列采样 + 跳过视口顶部/底部/两侧边缘的行列匹配，寻找相邻帧的垂直位移；
/// - 全部行对齐时匹配比例最高；平局取平均差异更小、再取位移更小者，因此位移 0（画面未变化）优先；
/// - 无法达到最低匹配比例时返回“无重叠”，不追加任何像素，保留已验证内容；
/// - 达到最大高度/内存上限时停止追加并返回 MaxHeightReached；
/// - 对光标、小动画等少量变化有容忍度（按采样点匹配比例判定）。
/// </summary>
public sealed class ScrollStitcher
{
    private readonly object _gate = new();
    private readonly ScrollStitchOptions _options;
    private readonly int _width;
    private readonly int _height;
    private readonly int _topSkip;
    private readonly int _bottomSkip;
    private readonly int _sideMargin;
    private readonly int _sampleColumns;
    private readonly int[] _columns;
    private readonly int _minOverlapRows;
    private readonly int _maxAllowedHeight;

    private byte[] _buffer;
    private int _totalHeight;

    public ScrollStitcher(ReadOnlySpan<byte> firstFrame, int width, int height, ScrollStitchOptions? options = null)
    {
        _options = options ?? new ScrollStitchOptions();
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "视口宽高必须大于 0。");
        }

        if (width < 8 || height < 8)
        {
            throw new ArgumentException("长截图视口至少需要 8×8 物理像素。", nameof(width));
        }

        int frameBytes = checked(width * height * 4);
        if (firstFrame.Length != frameBytes)
        {
            throw new ArgumentException("首帧像素长度与宽高不一致。", nameof(firstFrame));
        }

        if (_options.MaxHeightPx < height)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "最大高度不能小于视口高度。");
        }

        if (_options.MaxBytes < frameBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "最大字节数不能小于单帧字节数。");
        }

        _width = width;
        _height = height;
        _topSkip = ResolveTopSkip(_options, height);
        _bottomSkip = ResolveBottomSkip(_options, height);
        _minOverlapRows = ResolveMinOverlap(_options, height, _topSkip, _bottomSkip);
        _sideMargin = ResolveSideMargin(_options, width);
        _sampleColumns = Math.Max(4, Math.Min(_options.SampleColumns, 64));
        _columns = BuildColumns(width, _sideMargin, _sampleColumns);

        long byteLimitedHeight = _options.MaxBytes / (width * 4L);
        _maxAllowedHeight = (int)Math.Max(height, Math.Min(_options.MaxHeightPx, byteLimitedHeight));

        _buffer = new byte[frameBytes];
        firstFrame.CopyTo(_buffer);
        _totalHeight = height;
    }

    public int Width => _width;

    public int Height => _height;

    public int TotalHeight
    {
        get
        {
            lock (_gate)
            {
                return _totalHeight;
            }
        }
    }

    public int MaxAllowedHeight => _maxAllowedHeight;

    /// <summary>当前已拼接像素（紧密 BGRA，长度 = TotalHeight × Width × 4）；仅在下一次追加前有效。</summary>
    public ReadOnlySpan<byte> Pixels
    {
        get
        {
            lock (_gate)
            {
                return _buffer.AsSpan(0, _totalHeight * _width * 4);
            }
        }
    }

    /// <summary>追加一帧；不会抛出与图像内容有关的异常，失败以 StitchOutcome 返回且保持当前拼接结果不变。</summary>
    public StitchOutcome TryAppend(ReadOnlySpan<byte> newFrame)
    {
        lock (_gate)
        {
            if (newFrame.Length != _width * _height * 4)
            {
                return new StitchOutcome(StitchStatus.InvalidFrame, 0, _totalHeight, Loc.T("新帧尺寸与首帧不一致，已忽略"));
            }

            if (_totalHeight >= _maxAllowedHeight)
            {
                return new StitchOutcome(StitchStatus.MaxHeightReached, 0, _totalHeight, Loc.F($"已达到最大高度/内存上限（{_maxAllowedHeight}px），停止继续拼接"));
            }

            ReadOnlySpan<byte> previous = _buffer.AsSpan((_totalHeight - _height) * _width * 4, _height * _width * 4);
            int? offset = FindVerticalOffsetCore(previous, newFrame, _width, _height, _options);
            if (offset is null)
            {
                return new StitchOutcome(StitchStatus.NoOverlap, 0, _totalHeight, Loc.T("未找到重叠区域（滚动过快、画面变化过大或已越过末尾），已保留当前结果"));
            }

            int shift = offset.Value;
            if (shift == 0)
            {
                return new StitchOutcome(StitchStatus.Duplicate, 0, _totalHeight, Loc.T("画面未变化（位移 0，已忽略；可能已到末尾）"));
            }

            if (_totalHeight + shift > _maxAllowedHeight)
            {
                return new StitchOutcome(StitchStatus.MaxHeightReached, 0, _totalHeight, Loc.F($"继续拼接将超过最大高度/内存上限（{_maxAllowedHeight}px），停止继续拼接"));
            }

            int newTotal = _totalHeight + shift;
            EnsureCapacity(newTotal);
            int copyBytes = shift * _width * 4;
            newFrame.Slice((_height - shift) * _width * 4, copyBytes)
                .CopyTo(_buffer.AsSpan(_totalHeight * _width * 4, copyBytes));
            _totalHeight = newTotal;

            return new StitchOutcome(StitchStatus.Appended, shift, _totalHeight, Loc.F($"已拼接 +{shift}px，总高 {_totalHeight}px"));
        }
    }

    /// <summary>返回当前拼接结果的独立副本（紧密 BGRA，可直接用于生成位图）。</summary>
    public byte[] SnapshotBgra()
    {
        lock (_gate)
        {
            var copy = new byte[_totalHeight * _width * 4];
            Buffer.BlockCopy(_buffer, 0, copy, 0, copy.Length);
            return copy;
        }
    }

    /// <summary>独立函数：在两帧之间寻找垂直位移（像素行）。0 表示未移动（重复帧），null 表示无重叠。</summary>
    public static int? FindVerticalOffset(
        ReadOnlySpan<byte> previousFrame,
        ReadOnlySpan<byte> newFrame,
        int width,
        int height,
        ScrollStitchOptions? options = null)
    {
        ScrollStitchOptions opt = options ?? new ScrollStitchOptions();
        if (width < 8 || height < 8)
        {
            throw new ArgumentException("视口至少需要 8×8 物理像素。", nameof(width));
        }

        int frameBytes = checked(width * height * 4);
        if (previousFrame.Length != frameBytes || newFrame.Length != frameBytes)
        {
            throw new ArgumentException("帧像素长度与宽高不一致。");
        }

        return FindVerticalOffsetCore(previousFrame, newFrame, width, height, opt);
    }

    /// <summary>两帧在位移 0（跳过边缘行列）下的匹配比例，用于“画面稳定”判定（1.0 = 完全一致）。</summary>
    public static double ComputeMatchRatio(
        ReadOnlySpan<byte> previousFrame,
        ReadOnlySpan<byte> newFrame,
        int width,
        int height,
        ScrollStitchOptions? options = null)
    {
        ScrollStitchOptions opt = options ?? new ScrollStitchOptions();
        int topSkip = ResolveTopSkip(opt, height);
        int bottomSkip = ResolveBottomSkip(opt, height);
        int sideMargin = ResolveSideMargin(opt, width);
        int[] columns = BuildColumns(width, sideMargin, Math.Max(4, Math.Min(opt.SampleColumns, 64)));
        int rStart = topSkip;
        int rEnd = height - bottomSkip;
        if (rEnd <= rStart)
        {
            return 0;
        }

        int stride = width * 4;
        int total = 0;
        int close = 0;
        for (int r = rStart; r < rEnd; r++)
        {
            int rowOffset = r * stride;
            for (int c = 0; c < columns.Length; c++)
            {
                int i = rowOffset + columns[c] * 4;
                int diff = Math.Abs(previousFrame[i] - newFrame[i]) +
                           Math.Abs(previousFrame[i + 1] - newFrame[i + 1]) +
                           Math.Abs(previousFrame[i + 2] - newFrame[i + 2]);
                total++;
                if (diff <= opt.PixelToleranceSum)
                {
                    close++;
                }
            }
        }

        return total == 0 ? 0 : close / (double)total;
    }

    /// <summary>判断两帧是否可视为同一静止画面（默认 99.5% 采样点相近）。</summary>
    public static bool AreFramesNearlyEqual(
        ReadOnlySpan<byte> previousFrame,
        ReadOnlySpan<byte> newFrame,
        int width,
        int height,
        ScrollStitchOptions? options = null,
        double threshold = 0.995) =>
        ComputeMatchRatio(previousFrame, newFrame, width, height, options) >= threshold;

    private static int? FindVerticalOffsetCore(
        ReadOnlySpan<byte> previousFrame,
        ReadOnlySpan<byte> newFrame,
        int width,
        int height,
        ScrollStitchOptions opt)
    {
        int topSkip = ResolveTopSkip(opt, height);
        int bottomSkip = ResolveBottomSkip(opt, height);
        int minOverlap = ResolveMinOverlap(opt, height, topSkip, bottomSkip);
        int sideMargin = ResolveSideMargin(opt, width);
        int sampleColumns = Math.Max(4, Math.Min(opt.SampleColumns, 64));
        int[] columns = BuildColumns(width, sideMargin, sampleColumns);
        int stride = width * 4;
        int tolerance = Math.Max(0, opt.PixelToleranceSum);
        double minRatio = Math.Clamp(opt.MinMatchRatio, 0.0, 1.0);

        double bestRatio = -1.0;
        double bestAvgDiff = double.MaxValue;
        int bestShift = -1;

        // s = 0 也作为候选（用于重复帧/静止画面）；平局时更小位移优先，因此静止时会返回 0。
        int maxShift = height - 1;
        for (int s = 0; s <= maxShift; s++)
        {
            int rStart = topSkip;
            int rEnd = height - s - bottomSkip; // 不含
            int overlapRows = rEnd - rStart;
            if (overlapRows < minOverlap)
            {
                break; // 更大 s 的重叠只会更少
            }

            int total = overlapRows * columns.Length;
            int close = 0;
            long diffSum = 0;
            int processed = 0;
            bool aborted = false;

            for (int r = rStart; r < rEnd; r++)
            {
                int oldRow = (r + s) * stride;
                int newRow = r * stride;
                for (int c = 0; c < columns.Length; c++)
                {
                    int oi = oldRow + columns[c] * 4;
                    int ni = newRow + columns[c] * 4;
                    int diff = Math.Abs(previousFrame[oi] - newFrame[ni]) +
                               Math.Abs(previousFrame[oi + 1] - newFrame[ni + 1]) +
                               Math.Abs(previousFrame[oi + 2] - newFrame[ni + 2]);
                    if (diff <= tolerance)
                    {
                        close++;
                    }

                    diffSum += diff;
                }

                processed += columns.Length;

                // 早停：即便剩余采样点全部匹配，也无法达到最低比例或当前最优比例。
                int remaining = total - processed;
                double upperBound = (close + remaining) / (double)total;
                if (upperBound < minRatio - 1e-12)
                {
                    aborted = true;
                    break;
                }

                if (bestShift >= 0 && upperBound < bestRatio - 1e-12)
                {
                    aborted = true;
                    break;
                }
            }

            if (aborted)
            {
                continue;
            }

            double ratio = close / (double)total;
            if (ratio < minRatio - 1e-12)
            {
                continue;
            }

            double avgDiff = diffSum / (double)total;
            bool better = false;
            if (bestShift < 0 || ratio > bestRatio + 1e-9)
            {
                better = true;
            }
            else if (Math.Abs(ratio - bestRatio) <= 1e-9)
            {
                if (avgDiff < bestAvgDiff - 1e-9)
                {
                    better = true;
                }
                else if (Math.Abs(avgDiff - bestAvgDiff) <= 1e-9 && s < bestShift)
                {
                    better = true;
                }
            }

            if (better)
            {
                bestShift = s;
                bestRatio = ratio;
                bestAvgDiff = avgDiff;
            }
        }

        return bestShift >= 0 ? bestShift : null;
    }

    private void EnsureCapacity(int requiredHeight)
    {
        int requiredBytes = checked(requiredHeight * _width * 4);
        if (requiredBytes <= _buffer.Length)
        {
            return;
        }

        long doubled = Math.Min((long)_maxAllowedHeight, Math.Max(requiredHeight, (long)_totalHeight * 2));
        int newCapacityBytes = checked((int)Math.Min((long)_maxAllowedHeight * _width * 4, Math.Max(requiredBytes, doubled * _width * 4)));
        Array.Resize(ref _buffer, newCapacityBytes);
    }

    private static int[] BuildColumns(int width, int sideMargin, int sampleColumns)
    {
        int left = Math.Clamp(sideMargin, 0, Math.Max(0, width / 4));
        int right = Math.Max(left + 1, width - 1 - left);
        int inner = right - left + 1;
        int count = Math.Max(1, Math.Min(sampleColumns, inner));
        var columns = new int[count];
        for (int i = 0; i < count; i++)
        {
            int column = left + (int)((i + 0.5) * inner / count);
            columns[i] = Math.Clamp(column, 0, width - 1);
        }

        return columns;
    }

    private static int ResolveTopSkip(ScrollStitchOptions opt, int height)
    {
        if (opt.TopSkipRows is int explicitValue)
        {
            return Math.Clamp(explicitValue, 0, Math.Max(0, height / 3));
        }

        int auto = Math.Clamp(height / 25, 4, 48);
        return Math.Min(auto, Math.Max(0, height / 10));
    }

    private static int ResolveBottomSkip(ScrollStitchOptions opt, int height)
    {
        if (opt.BottomSkipRows is int explicitValue)
        {
            return Math.Clamp(explicitValue, 0, Math.Max(0, height / 3));
        }

        int auto = Math.Clamp(height / 30, 4, 36);
        return Math.Min(auto, Math.Max(0, height / 10));
    }

    private static int ResolveSideMargin(ScrollStitchOptions opt, int width)
    {
        if (opt.SideMarginColumns is int explicitValue)
        {
            return Math.Clamp(explicitValue, 0, Math.Max(0, width / 3));
        }

        int auto = Math.Clamp(width / 40, 12, 32);
        return Math.Min(auto, Math.Max(0, width / 5));
    }

    private static int ResolveMinOverlap(ScrollStitchOptions opt, int height, int topSkip, int bottomSkip)
    {
        if (opt.MinOverlapRows is int explicitValue)
        {
            return Math.Max(1, explicitValue);
        }

        int auto = Math.Clamp(height / 20, 8, 40);
        int maxPossible = Math.Max(1, height - topSkip - bottomSkip - 4);
        return Math.Min(auto, maxPossible);
    }
}
