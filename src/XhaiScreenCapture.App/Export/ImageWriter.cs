using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using XhaiScreenCapture.Core.Export;

namespace XhaiScreenCapture.App.Output;

/// <summary>
/// v0.18 图片保存编码器：PNG（WPF 无损，保留 alpha）/ JPG（WPF JpegBitmapEncoder，透明合成到白底）/
/// WebP（SixLabors.ImageSharp 4.1.4 有损编码，保留 alpha）。质量档 65 / 80 / 92 仅对 JPG/WebP 生效。
/// 历史记录与剪贴板仍固定使用 PngWriter（PNG 副本），不经过本类。
/// </summary>
public static class ImageWriter
{
    public static void Save(BitmapSource image, string path, SaveFormat format, ImageQuality quality)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        Encode(image, stream, format, quality);
        stream.Flush(flushToDisk: true);
    }

    public static void Encode(BitmapSource image, Stream output, SaveFormat format, ImageQuality quality)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(output);

        switch (format)
        {
            case SaveFormat.Png:
                PngWriter.Encode(image, output);
                break;
            case SaveFormat.Jpg:
                EncodeJpeg(image, output, quality);
                break;
            case SaveFormat.Webp:
                EncodeWebp(image, output, quality);
                break;
            default:
                PngWriter.Encode(image, output);
                break;
        }
    }

    public static byte[] EncodeToBytes(BitmapSource image, SaveFormat format, ImageQuality quality)
    {
        using var stream = new MemoryStream();
        Encode(image, stream, format, quality);
        return stream.ToArray();
    }

    private static void EncodeJpeg(BitmapSource image, Stream output, ImageQuality quality)
    {
        BitmapSource flattened = FlattenToWhite(image);
        var encoder = new JpegBitmapEncoder
        {
            QualityLevel = ImageQualities.GetLevel(quality),
        };
        encoder.Frames.Add(BitmapFrame.Create(flattened));
        encoder.Save(output);
    }

    private static void EncodeWebp(BitmapSource image, Stream output, ImageQuality quality)
    {
        BitmapSource bgra = ToBgra32(image);
        int width = bgra.PixelWidth;
        int height = bgra.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[stride * height];
        bgra.CopyPixels(pixels, stride, 0);

        using Image<Bgra32> webpImage = Image.LoadPixelData<Bgra32>(pixels, width, height);
        var encoder = new WebpEncoder
        {
            FileFormat = WebpFileFormatType.Lossy,
            Quality = ImageQualities.GetLevel(quality),
        };
        webpImage.Save(output, encoder);
    }

    /// <summary>把任意 BitmapSource 转为直通 alpha 的 Bgra32（WebP 编码输入；保留透明像素）。</summary>
    private static BitmapSource ToBgra32(BitmapSource image)
    {
        if (image.Format == PixelFormats.Bgra32)
        {
            return image;
        }

        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        converted.Freeze();
        return converted;
    }

    /// <summary>
    /// 把任意 BitmapSource 的透明像素合成到白色背景并转为不透明 Bgra32（JPG 编码输入）。
    /// Bgra32（直通 alpha）按 out = c*a + 255*(1-a) 合成；Pbgra32（预乘 alpha）按 out = c + (255-a) 合成；
    /// 无 alpha 的格式原样保留像素；输出 alpha 恒为 255。
    /// </summary>
    public static BitmapSource FlattenToWhite(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);

        BitmapSource source = image;
        PixelFormat format = source.Format;
        if (format != PixelFormats.Bgra32 && format != PixelFormats.Pbgra32 && format != PixelFormats.Bgr32)
        {
            var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            source = converted;
            format = PixelFormats.Bgra32;
        }

        int width = source.PixelWidth;
        int height = source.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[stride * height];
        source.CopyPixels(pixels, stride, 0);

        bool premultiplied = format == PixelFormats.Pbgra32;
        bool hasAlpha = format != PixelFormats.Bgr32;
        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte alpha = hasAlpha ? pixels[i + 3] : (byte)255;
            if (!hasAlpha || alpha == 255)
            {
                pixels[i + 3] = 255;
                continue;
            }

            if (alpha == 0)
            {
                pixels[i] = 255;
                pixels[i + 1] = 255;
                pixels[i + 2] = 255;
                pixels[i + 3] = 255;
                continue;
            }

            if (premultiplied)
            {
                int add = 255 - alpha;
                pixels[i] = (byte)Math.Min(255, pixels[i] + add);
                pixels[i + 1] = (byte)Math.Min(255, pixels[i + 1] + add);
                pixels[i + 2] = (byte)Math.Min(255, pixels[i + 2] + add);
            }
            else
            {
                int inverse = 255 - alpha;
                pixels[i] = (byte)((pixels[i] * alpha + 255 * inverse + 127) / 255);
                pixels[i + 1] = (byte)((pixels[i + 1] * alpha + 255 * inverse + 127) / 255);
                pixels[i + 2] = (byte)((pixels[i + 2] * alpha + 255 * inverse + 127) / 255);
            }

            pixels[i + 3] = 255;
        }

        double dpiX = image.DpiX > 0 ? image.DpiX : 96;
        double dpiY = image.DpiY > 0 ? image.DpiY : 96;
        BitmapSource result = BitmapSource.Create(width, height, dpiX, dpiY, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }
}
