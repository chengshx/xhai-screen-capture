using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Magnifier;

namespace XhaiScreenCapture.App.Capture;

/// <summary>
/// 一帧冻结的单显示器截图：Original 用于预览与最终合成，BGRA 原始像素用于按需生成马赛克位图。
/// 位图 DPI 固定为 96，使位图像素坐标与物理屏幕像素一一对应。
/// </summary>
public sealed class FrozenFrame
{
    private readonly byte[] _bgra;
    private readonly Dictionary<int, BitmapSource> _pixelatedCache = new();
    private readonly Dictionary<int, BitmapSource> _blurCache = new();

    public FrozenFrame(PixelRect bounds, byte[] bgra, BitmapSource original, bool captured = true)
    {
        ArgumentNullException.ThrowIfNull(bgra);
        ArgumentNullException.ThrowIfNull(original);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bounds), "冻结帧尺寸必须大于 0。");
        }

        if (bgra.Length < bounds.Width * bounds.Height * 4)
        {
            throw new ArgumentException("像素缓冲区长度不足。", nameof(bgra));
        }

        Bounds = bounds;
        Width = bounds.Width;
        Height = bounds.Height;
        _bgra = bgra;
        Original = original;
        Captured = captured;
    }

    public PixelRect Bounds { get; }

    public int Width { get; }

    public int Height { get; }

    /// <summary>BitBlt 是否成功；失败时画面为黑色占位。</summary>
    public bool Captured { get; }

    public BitmapSource Original { get; }

    /// <summary>读取冻结帧原始物理像素（全局坐标；越界夹到本显示器边缘）。不重新截屏。</summary>
    public RgbColor GetSampledColor(PixelPoint globalPoint)
    {
        int x = Math.Clamp(globalPoint.X - Bounds.X, 0, Width - 1);
        int y = Math.Clamp(globalPoint.Y - Bounds.Y, 0, Height - 1);
        return PixelSampler.GetPixel(_bgra, Width, Height, Width * 4, x, y);
    }

    /// <summary>读取冻结帧以 globalPoint 为中心的 (2*radius+1)² 物理像素邻域（行优先，越界夹到边缘）。</summary>
    public RgbColor[] GetNeighborhood(PixelPoint globalPoint, int radius = MagnifierMetrics.SampleRadius)
    {
        int x = globalPoint.X - Bounds.X;
        int y = globalPoint.Y - Bounds.Y;
        return PixelSampler.GetNeighborhood(_bgra, Width, Height, Width * 4, x, y, radius);
    }

    /// <summary>复制冻结帧中某个全局物理矩形区域的原始 BGRA 像素（紧密排列，宽高 = 矩形宽高），不重新截屏。</summary>
    public byte[] CopyRegionBgra(PixelRect globalRect)
    {
        PixelRect r = globalRect.Intersect(Bounds);
        if (r.IsEmpty || r != globalRect)
        {
            throw new ArgumentOutOfRangeException(nameof(globalRect), "区域必须完整位于冻结帧（当前显示器）范围内。");
        }

        int localX = r.X - Bounds.X;
        int localY = r.Y - Bounds.Y;
        int rowBytes = r.Width * 4;
        var result = new byte[rowBytes * r.Height];
        for (int y = 0; y < r.Height; y++)
        {
            Buffer.BlockCopy(_bgra, ((localY + y) * Width + localX) * 4, result, y * rowBytes, rowBytes);
        }

        return result;
    }

    /// <summary>按块大小惰性生成像素化位图，供预览与导出共用；仅允许在 UI 线程调用。</summary>
    public BitmapSource GetPixelated(int blockSize)
    {
        if (blockSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockSize));
        }

        if (_pixelatedCache.TryGetValue(blockSize, out var cached))
        {
            return cached;
        }

        byte[] pixels = MosaicPixelator.Pixelate(_bgra, Width, Height, Width * 4, blockSize);
        var bitmap = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgr32, null, pixels, Width * 4);
        bitmap.Freeze();
        _pixelatedCache[blockSize] = bitmap;
        return bitmap;
    }

    /// <summary>v0.15：按标注的样式/大小惰性生成马赛克位图（像素化或高斯模糊），供预览与导出共用；仅 UI 线程调用。</summary>
    public BitmapSource GetMosaic(MosaicStyle style, int blockSize)
    {
        if (blockSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockSize));
        }

        if (style == MosaicStyle.Pixelate)
        {
            return GetPixelated(blockSize);
        }

        if (_blurCache.TryGetValue(blockSize, out BitmapSource? cached))
        {
            return cached;
        }

        byte[] pixels = MosaicPixelator.GaussianBlur(_bgra, Width, Height, Width * 4, blockSize);
        var bitmap = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgr32, null, pixels, Width * 4);
        bitmap.Freeze();
        _blurCache[blockSize] = bitmap;
        return bitmap;
    }
}
