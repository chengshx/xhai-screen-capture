using XhaiScreenCapture.Core.Annotations;

namespace XhaiScreenCapture.Core.Magnifier;

/// <summary>
/// 直接从冻结帧的 BGRA 像素缓冲区取色/取邻域（纯逻辑，不重新截屏）。
/// 缓冲区布局与 GDI 顶朝下 DIB 一致：每像素 B,G,R,A；坐标越界时夹到图像边缘（edge clamp）。
/// </summary>
public static class PixelSampler
{
    public const int MaxRadius = 64;

    public static RgbColor GetPixel(ReadOnlySpan<byte> bgra, int width, int height, int stride, int x, int y)
    {
        ValidateBuffer(bgra.Length, width, height, stride);
        return GetPixelUnchecked(bgra, width, height, stride, Math.Clamp(x, 0, width - 1), Math.Clamp(y, 0, height - 1));
    }

    /// <summary>
    /// 返回以 (centerX, centerY) 为中心、(2*radius+1)×(2*radius+1) 的颜色邻域，按行优先排列；
    /// 中心点位于索引 radius * size + radius；越界像素取最近的边缘像素。
    /// </summary>
    public static RgbColor[] GetNeighborhood(ReadOnlySpan<byte> bgra, int width, int height, int stride, int centerX, int centerY, int radius)
    {
        ValidateBuffer(bgra.Length, width, height, stride);
        if (radius < 0 || radius > MaxRadius)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), $"半径必须在 0..{MaxRadius} 之间。");
        }

        int size = radius * 2 + 1;
        var result = new RgbColor[size * size];
        for (int dy = -radius; dy <= radius; dy++)
        {
            int y = Math.Clamp(centerY + dy, 0, height - 1);
            for (int dx = -radius; dx <= radius; dx++)
            {
                int x = Math.Clamp(centerX + dx, 0, width - 1);
                result[(dy + radius) * size + (dx + radius)] = GetPixelUnchecked(bgra, width, height, stride, x, y);
            }
        }

        return result;
    }

    /// <summary>取邻域中心像素；等价于 GetNeighborhood(...)[radius * size + radius]。</summary>
    public static RgbColor GetCenterColor(ReadOnlySpan<byte> bgra, int width, int height, int stride, int centerX, int centerY, int radius)
    {
        ValidateBuffer(bgra.Length, width, height, stride);
        if (radius < 0 || radius > MaxRadius)
        {
            throw new ArgumentOutOfRangeException(nameof(radius));
        }

        return GetPixel(bgra, width, height, stride, centerX, centerY);
    }

    private static RgbColor GetPixelUnchecked(ReadOnlySpan<byte> bgra, int width, int height, int stride, int x, int y)
    {
        int index = y * stride + x * 4;
        return new RgbColor(bgra[index + 2], bgra[index + 1], bgra[index]);
    }

    private static void ValidateBuffer(int length, int width, int height, int stride)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "位图宽高必须大于 0。");
        }

        if (stride < width * 4)
        {
            throw new ArgumentOutOfRangeException(nameof(stride), "stride 小于 width * 4。");
        }

        if (length < stride * height)
        {
            throw new ArgumentException("像素缓冲区长度不足。");
        }
    }
}
