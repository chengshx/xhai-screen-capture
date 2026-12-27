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
        using var pngStream = new MemoryStream(png, writable: false);

        var dataObject = new WinForms.DataObject();
        dataObject.SetImage(bitmap);
        // 额外提供原始 PNG 字节流，供浏览器/支持 PNG 格式的程序直接读取。
        dataObject.SetData("PNG", false, pngStream);

        // copy: true 立即落盘到剪贴板；内置重试应对剪贴板被其他程序短暂占用。
        WinForms.Clipboard.SetDataObject(dataObject, copy: true, retryTimes: 10, retryDelay: 50);
    }

    /// <summary>写入纯文本（取色按 C 时复制 "#RRGGBB"）。使用 UnicodeText，立即落盘并带重试。</summary>
    public static void CopyText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        WinForms.Clipboard.SetDataObject(text, copy: true, retryTimes: 10, retryDelay: 30);
    }
}
