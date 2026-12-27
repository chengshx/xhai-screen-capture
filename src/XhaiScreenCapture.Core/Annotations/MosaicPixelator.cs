namespace XhaiScreenCapture.Core.Annotations;

/// <summary>
/// 对 BGRA32（每像素 4 字节：B,G,R,A）位图做块状马赛克。纯逻辑，不依赖任何图形库。
/// </summary>
public static class MosaicPixelator
{
    public const int BytesPerPixel = 4;

    /// <summary>
    /// 返回紧密排列（stride = width * 4）的马赛克 BGRA 缓冲区。
    /// 每个 blockSize×blockSize 块内取原像素平均值，边缘不足一块时按实际像素数取平均；Alpha 固定为 255。
    /// </summary>
    public static byte[] Pixelate(ReadOnlySpan<byte> bgra, int width, int height, int stride, int blockSize)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "位图宽高必须大于 0。");
        }

        if (blockSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockSize), "马赛克块大小必须大于 0。");
        }

        if (stride < width * BytesPerPixel)
        {
            throw new ArgumentOutOfRangeException(nameof(stride), "stride 小于 width * 4。");
        }

        if (bgra.Length < stride * height)
        {
            throw new ArgumentException("像素缓冲区长度不足。", nameof(bgra));
        }

        var output = new byte[width * height * BytesPerPixel];

        for (int blockY = 0; blockY < height; blockY += blockSize)
        {
            int yEnd = Math.Min(blockY + blockSize, height);
            for (int blockX = 0; blockX < width; blockX += blockSize)
            {
                int xEnd = Math.Min(blockX + blockSize, width);
                long sumB = 0;
                long sumG = 0;
                long sumR = 0;

                for (int y = blockY; y < yEnd; y++)
                {
                    int row = y * stride;
                    for (int x = blockX; x < xEnd; x++)
                    {
                        int i = row + x * BytesPerPixel;
                        sumB += bgra[i];
                        sumG += bgra[i + 1];
                        sumR += bgra[i + 2];
                    }
                }

                int count = (xEnd - blockX) * (yEnd - blockY);
                byte avgB = (byte)(sumB / count);
                byte avgG = (byte)(sumG / count);
                byte avgR = (byte)(sumR / count);

                for (int y = blockY; y < yEnd; y++)
                {
                    int row = y * width * BytesPerPixel;
                    for (int x = blockX; x < xEnd; x++)
                    {
                        int o = row + x * BytesPerPixel;
                        output[o] = avgB;
                        output[o + 1] = avgG;
                        output[o + 2] = avgR;
                        output[o + 3] = 255;
                    }
                }
            }
        }

        return output;
    }
}
