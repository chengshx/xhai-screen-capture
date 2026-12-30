using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WinForms = System.Windows.Forms;

namespace XhaiScreenCapture.App.Output;

/// <summary>
/// 写入系统剪贴板。同时提供 CF_BITMAP / CF_DIB（WinForms DataObject 自动转换）与 PNG 流，
/// 以兼容微信、QQ、画图、Word 等不同读取方式的程序。必须在 STA 线程调用。
/// </summary>
public static class ClipboardWriter
{
    public static void Copy(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        SetImageDataObject(image, null);
    }

    /// <summary>
    /// v0.22：GIF 保存后写入剪贴板：同时提供 FileDrop/CF_HDROP（指向已保存 .gif 文件，供聊天/浏览器/资源管理器粘贴动图）
    /// 与首帧位图/PNG/DIB（供只接受静态图的目标至少粘贴首帧）；另提供原始 GIF 字节流格式 "GIF"。
    /// 必须在 STA 线程调用。
    /// </summary>
    public static void CopyGif(string gifPath, BitmapSource firstFrameImage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gifPath);
        ArgumentNullException.ThrowIfNull(firstFrameImage);
        string fullPath = Path.GetFullPath(gifPath);
        byte[] gifBytes = File.ReadAllBytes(fullPath);
        SetImageDataObject(firstFrameImage, dataObject =>
        {
            dataObject.SetData(WinForms.DataFormats.FileDrop, new[] { fullPath });
            dataObject.SetData("FileName", fullPath);
            dataObject.SetData("FileNameW", fullPath);
            dataObject.SetData("GIF", false, new MemoryStream(gifBytes, writable: false));
        });
    }

    private static void SetImageDataObject(BitmapSource image, Action<WinForms.DataObject>? addExtraFormats)
    {
        int width = image.PixelWidth;
        int height = image.PixelHeight;
        BitmapSource bgraSource = image.Format == PixelFormats.Bgra32
            ? image
            : new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);

        int stride = width * 4;
        var pixels = new byte[stride * height];
        bgraSource.CopyPixels(pixels, stride, 0);

        using var bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < height; y++)
            {
                Marshal.Copy(pixels, y * stride, IntPtr.Add(data.Scan0, y * data.Stride), stride);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        byte[] png = PngWriter.EncodeToBytes(image);
        // 流需在 SetDataObject 期间保持可用；MemoryStream 由 GC 回收（与原实现一致，不提前 Dispose）。
        var pngStream = new MemoryStream(png, writable: false);
        var dibV5Stream = new MemoryStream(BuildDibV5(pixels, width, height), writable: false);
        var dibStream = new MemoryStream(BuildDib(pixels, width, height), writable: false);

        var dataObject = new WinForms.DataObject();
        dataObject.SetImage(bitmap);
        // 额外提供带 alpha 的 CF_DIBV5 与 CF_DIB 字节流（多边形截图的透明外区），以及原始 PNG 字节流，
        // 供支持透明度的程序（浏览器/Office/图像工具等）读取；个别只读 CF_BITMAP 的目标可能显示不透明背景。
        dataObject.SetData("Format17", false, dibV5Stream);
        dataObject.SetData(WinForms.DataFormats.Dib, false, dibStream);
        dataObject.SetData("PNG", false, pngStream);
        addExtraFormats?.Invoke(dataObject);
        // copy: true 立即落盘到剪贴板；内置重试应对剪贴板被其他程序短暂占用。
        WinForms.Clipboard.SetDataObject(dataObject, copy: true, retryTimes: 10, retryDelay: 50);
    }

    /// <summary>写入纯文本（取色按 C 时复制 "#RRGGBB"）。使用 UnicodeText，立即落盘并带重试。</summary>
    public static void CopyText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        WinForms.Clipboard.SetDataObject(text, copy: true, retryTimes: 10, retryDelay: 30);
    }

    /// <summary>CF_DIBV5：BITMAPV5HEADER(124 字节) + 自下而上 AGRA/BGRA 像素（带 alpha）。</summary>
    private static byte[] BuildDibV5(byte[] bgraTopDown, int width, int height)
    {
        using var stream = new MemoryStream(124 + width * height * 4);
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write((uint)124);
        writer.Write(width);
        writer.Write(height);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write((uint)3); // BI_BITFIELDS
        writer.Write((uint)(width * height * 4));
        writer.Write(0);
        writer.Write(0);
        writer.Write((uint)0);
        writer.Write((uint)0);
        writer.Write((uint)0x00FF0000); // R
        writer.Write((uint)0x0000FF00); // G
        writer.Write((uint)0x000000FF); // B
        writer.Write((uint)0xFF000000); // A
        writer.Write((uint)0x73524742); // LCS_sRGB
        for (int i = 0; i < 9; i++)
        {
            writer.Write((uint)0);
        }

        for (int i = 0; i < 3; i++)
        {
            writer.Write((uint)0);
        }

        writer.Write((uint)0); // bV5Intent
        writer.Write((uint)0); // bV5ProfileData
        writer.Write((uint)0); // bV5ProfileSize
        writer.Write((uint)0); // bV5Reserved
        WriteBottomUpPixels(writer, bgraTopDown, width, height);
        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>CF_DIB：BITMAPINFOHEADER(40 字节) + 自下而上 32 位 BGRA 像素。</summary>
    private static byte[] BuildDib(byte[] bgraTopDown, int width, int height)
    {
        using var stream = new MemoryStream(40 + width * height * 4);
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write((uint)40);
        writer.Write(width);
        writer.Write(height);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write((uint)0); // BI_RGB
        writer.Write((uint)(width * height * 4));
        writer.Write(0);
        writer.Write(0);
        writer.Write((uint)0);
        writer.Write((uint)0);
        WriteBottomUpPixels(writer, bgraTopDown, width, height);
        writer.Flush();
        return stream.ToArray();
    }

    private static void WriteBottomUpPixels(BinaryWriter writer, byte[] bgraTopDown, int width, int height)
    {
        int rowBytes = width * 4;
        for (int y = height - 1; y >= 0; y--)
        {
            writer.Write(bgraTopDown, y * rowBytes, rowBytes);
        }
    }
}
