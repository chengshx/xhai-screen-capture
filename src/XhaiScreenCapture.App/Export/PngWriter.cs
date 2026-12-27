using System.IO;
using System.Windows.Media.Imaging;

namespace XhaiScreenCapture.App.Output;

/// <summary>PNG 编码与保存。</summary>
public static class PngWriter
{
    public static void Save(BitmapSource image, string path)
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
        Encode(image, stream);
        stream.Flush(flushToDisk: true);
    }

    public static void Encode(BitmapSource image, Stream output)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(output);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(output);
    }

    public static byte[] EncodeToBytes(BitmapSource image)
    {
        using var stream = new MemoryStream();
        Encode(image, stream);
        return stream.ToArray();
    }
}
