using System.Windows.Media;
using XhaiScreenCapture.Core.Ui;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Qr;
using ZXing;
using ZXing.Common;

namespace XhaiScreenCapture.App.Qr;

internal sealed record QrDecodeResult(bool Success, IReadOnlyList<string> Contents, IReadOnlyList<string> Formats, string? ErrorMessage)
{
    public bool NoCode => Success && Contents.Count == 0;

    public static QrDecodeResult Failure(string message) =>
        new(false, Array.Empty<string>(), Array.Empty<string>(), message);
}

/// <summary>
/// v0.17 本地二维码/条形码解码（ZXing.Net，纯托管，不联网）：
/// 将冻结原图/贴图当前图像转换为 BGRA32 后交给 ZXing 多码解码；支持 QR、Data Matrix、Aztec、
/// EAN-13/EAN-8、Code 128/39/93（不含易在普通文本/数字截图中误判的 UPC-E/ITF/Codabar）；结果按首次出现顺序去重。
/// </summary>
internal static class QrDecoderService
{
    private static readonly BarcodeFormat[] SupportedFormats =
    {
        BarcodeFormat.QR_CODE,
        BarcodeFormat.DATA_MATRIX,
        BarcodeFormat.AZTEC,
        BarcodeFormat.EAN_13,
        BarcodeFormat.EAN_8,
        BarcodeFormat.CODE_128,
        BarcodeFormat.CODE_39,
        BarcodeFormat.CODE_93,
    };

    public static QrDecodeResult Decode(BitmapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        if (width <= 0 || height <= 0)
        {
            return QrDecodeResult.Failure(Loc.T("选区图像为空，无法识别二维码或条形码。"));
        }

        try
        {
            BitmapSource bgraSource = source;
            if (source.Format != PixelFormats.Bgra32)
            {
                var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
                converted.Freeze();
                bgraSource = converted;
            }

            int stride = checked(width * 4);
            var pixels = new byte[checked(stride * height)];
            bgraSource.CopyPixels(pixels, stride, 0);

            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    TryInverted = true,
                    CharacterSet = "UTF-8",
                    PossibleFormats = new List<BarcodeFormat>(SupportedFormats),
                },
            };

            var luminance = new RGBLuminanceSource(pixels, width, height, RGBLuminanceSource.BitmapFormat.BGRA32);
            var results = new List<Result>();
            try
            {
                Result[]? multiple = reader.DecodeMultiple(luminance);
                if (multiple is not null)
                {
                    foreach (Result result in multiple)
                    {
                        if (result is not null && !string.IsNullOrEmpty(result.Text))
                        {
                            results.Add(result);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Info($"qr decode-multiple failed, fallback single: {ex.Message}");
            }

            if (results.Count == 0)
            {
                Result? single = reader.Decode(luminance);
                if (single is not null && !string.IsNullOrEmpty(single.Text))
                {
                    results.Add(single);
                }
            }

            IReadOnlyList<string> contents = QrContents.Deduplicate(results.Select(r => r.Text));
            var formats = new List<string>();
            var seenFormats = new HashSet<string>(StringComparer.Ordinal);
            foreach (Result result in results)
            {
                string format = result.BarcodeFormat.ToString();
                if (seenFormats.Add(format))
                {
                    formats.Add(format);
                }
            }

            AppLog.Info($"qr decoded source={width}x{height} count={contents.Count} raw={results.Count} formats=[{string.Join(",", formats)}]");
            return new QrDecodeResult(true, contents, formats.AsReadOnly(), null);
        }
        catch (Exception ex)
        {
            AppLog.Error("qr decode failed", ex);
            return QrDecodeResult.Failure(Loc.T("识别二维码/条形码失败：") + ex.Message);
        }
    }
}
