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

    /// <summary>
    /// v0.15 高斯模糊：对 BGRA32 位图执行可分离高斯模糊（边界像素夹紧），返回紧密排列（stride = width * 4）的 BGRA 缓冲区。
    /// radius 为高斯核半径（对应马赛克强度 6 / 10 / 16 物理像素），sigma = radius / 2；Alpha 固定为 255。
    /// </summary>
    public static byte[] GaussianBlur(ReadOnlySpan<byte> bgra, int width, int height, int stride, int radius)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "位图宽高必须大于 0。");
        }

        if (radius <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "高斯模糊半径必须大于 0。");
        }

        if (stride < width * BytesPerPixel)
        {
            throw new ArgumentOutOfRangeException(nameof(stride), "stride 小于 width * 4。");
        }

        if (bgra.Length < stride * height)
        {
            throw new ArgumentException("像素缓冲区长度不足。", nameof(bgra));
        }

        int kernelSize = radius * 2 + 1;
        double sigma = Math.Max(1.0, radius / 2.0);
        var weights = new double[kernelSize];
        double total = 0;
        for (int k = -radius; k <= radius; k++)
        {
            double w = Math.Exp(-(k * k) / (2.0 * sigma * sigma));
            weights[k + radius] = w;
            total += w;
        }

        const int Scale = 65536;
        var fixedWeights = new int[kernelSize];
        int fixedTotal = 0;
        int maxIndex = 0;
        for (int i = 0; i < kernelSize; i++)
        {
            fixedWeights[i] = (int)Math.Round(weights[i] / total * Scale);
            fixedTotal += fixedWeights[i];
            if (fixedWeights[i] > fixedWeights[maxIndex])
            {
                maxIndex = i;
            }
        }

        // 修正取整误差，使权重和恰为 65536（中心/最大权重微调，避免整体亮度漂移）。
        fixedWeights[maxIndex] += Scale - fixedTotal;

        byte[] source = bgra.ToArray();
        var temp = new byte[width * height * BytesPerPixel];
        var output = new byte[width * height * BytesPerPixel];
        bool parallel = (long)width * height * radius >= 2_000_000;
        if (parallel)
        {
            Parallel.For(0, height, y => BlurHorizontalRow(source, temp, width, y, stride, radius, fixedWeights));
            Parallel.For(0, width, x => BlurVerticalColumn(temp, output, width, height, x, radius, fixedWeights));
        }
        else
        {
            for (int y = 0; y < height; y++)
            {
                BlurHorizontalRow(source, temp, width, y, stride, radius, fixedWeights);
            }

            for (int x = 0; x < width; x++)
            {
                BlurVerticalColumn(temp, output, width, height, x, radius, fixedWeights);
            }
        }

        return output;
    }

    private static void BlurHorizontalRow(byte[] source, byte[] temp, int width, int y, int stride, int radius, int[] weights)
    {
        int sourceRow = y * stride;
        int tempRow = y * width * BytesPerPixel;
        for (int x = 0; x < width; x++)
        {
            int sumB = 0;
            int sumG = 0;
            int sumR = 0;
            for (int k = -radius; k <= radius; k++)
            {
                int sx = x + k;
                if (sx < 0)
                {
                    sx = 0;
                }
                else if (sx >= width)
                {
                    sx = width - 1;
                }

                int i = sourceRow + sx * BytesPerPixel;
                int w = weights[k + radius];
                sumB += source[i] * w;
                sumG += source[i + 1] * w;
                sumR += source[i + 2] * w;
            }

            int o = tempRow + x * BytesPerPixel;
            temp[o] = (byte)((sumB + 32768) >> 16);
            temp[o + 1] = (byte)((sumG + 32768) >> 16);
            temp[o + 2] = (byte)((sumR + 32768) >> 16);
            temp[o + 3] = 255;
        }
    }

    private static void BlurVerticalColumn(byte[] temp, byte[] output, int width, int height, int x, int radius, int[] weights)
    {
        int rowBytes = width * BytesPerPixel;
        for (int y = 0; y < height; y++)
        {
            int sumB = 0;
            int sumG = 0;
            int sumR = 0;
            for (int k = -radius; k <= radius; k++)
            {
                int sy = y + k;
                if (sy < 0)
                {
                    sy = 0;
                }
                else if (sy >= height)
                {
                    sy = height - 1;
                }

                int i = sy * rowBytes + x * BytesPerPixel;
                int w = weights[k + radius];
                sumB += temp[i] * w;
                sumG += temp[i + 1] * w;
                sumR += temp[i + 2] * w;
            }

            int o = y * rowBytes + x * BytesPerPixel;
            output[o] = (byte)((sumB + 32768) >> 16);
            output[o + 1] = (byte)((sumG + 32768) >> 16);
            output[o + 2] = (byte)((sumR + 32768) >> 16);
            output[o + 3] = 255;
        }
    }
}
