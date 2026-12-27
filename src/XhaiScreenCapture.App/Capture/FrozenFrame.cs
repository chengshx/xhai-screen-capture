using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Capture;

/// <summary>
/// 一帧冻结的单显示器截图：Original 用于预览与最终合成，BGRA 原始像素用于按需生成马赛克位图。
/// 位图 DPI 固定为 96，使位图像素坐标与物理屏幕像素一一对应。
/// </summary>
public sealed class FrozenFrame
{
    private readonly byte[] _bgra;
    private readonly Dictionary<int, BitmapSource> _pixelatedCache = new();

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
}
