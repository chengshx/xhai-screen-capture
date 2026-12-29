using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Ocr;

namespace XhaiScreenCapture.App.Ocr;

internal sealed record OcrWordData(string Text, OcrRect Rect);

internal sealed record OcrLineData(string Text, IReadOnlyList<OcrWordData> Words, OcrRect LineRect = default);

internal sealed record OcrRecognitionResult(
    bool Success,
    bool NoText,
    string Text,
    IReadOnlyList<OcrLineData> Lines,
    string EngineLanguage,
    OcrScaleInfo Scale,
    string? ErrorMessage)
{
    public static OcrRecognitionResult Failure(string message, string engineLanguage = "") =>
        new(false, false, string.Empty, Array.Empty<OcrLineData>(), engineLanguage, default, message);
}

/// <summary>
/// Windows 内置 OCR（Windows.Media.Ocr.OcrEngine，无第三方包）：
/// - 优先 zh-Hans-CN，其次 en-US；都没有时返回明确错误；
/// - 超过 OcrEngine.MaxImageDimension 时等比缩小后识别，并把每个词的包围盒映射回原图坐标系；
/// - 输出按行文本（OcrLine.Text 规范化、空行丢弃）与逐词坐标（原图物理像素，相对选区左上角）。
/// </summary>
internal static class OcrService
{
    public const string PreferredLanguage = "zh-Hans-CN";
    public const string FallbackLanguage = "en-US";

    public static OcrEngine? TryCreateEngine(out string languageTag, out string? error)
    {
        languageTag = string.Empty;
        error = null;
        try
        {
            List<string> available = OcrEngine.AvailableRecognizerLanguages.Select(l => l.LanguageTag).ToList();
            AppLog.Info($"ocr available-languages=[{string.Join(", ", available)}] max-dimension={OcrEngine.MaxImageDimension}");

            OcrEngine? engine = OcrEngine.TryCreateFromLanguage(new Language(PreferredLanguage));
            if (engine is null)
            {
                engine = OcrEngine.TryCreateFromLanguage(new Language(FallbackLanguage));
            }

            if (engine is null)
            {
                error = $"未找到可用的 OCR 语言包（需要 {PreferredLanguage} 或 {FallbackLanguage}；已安装：[{string.Join(", ", available)}]）。请在 Windows 设置中安装对应语言的 OCR 功能。";
                return null;
            }

            languageTag = engine.RecognizerLanguage.LanguageTag;
            return engine;
        }
        catch (Exception ex)
        {
            error = "初始化 Windows OCR 引擎失败：" + ex.Message;
            return null;
        }
    }

    public static async Task<OcrRecognitionResult> RecognizeAsync(BitmapSource sourceImage)
    {
        ArgumentNullException.ThrowIfNull(sourceImage);
        int sourceWidth = sourceImage.PixelWidth;
        int sourceHeight = sourceImage.PixelHeight;
        if (sourceWidth <= 0 || sourceHeight <= 0)
        {
            return OcrRecognitionResult.Failure("选区图像为空，无法识别文字。");
        }

        OcrEngine? engine = TryCreateEngine(out string engineLanguage, out string? engineError);
        if (engine is null)
        {
            return OcrRecognitionResult.Failure(engineError ?? "无法创建 OCR 引擎。");
        }

        int maxDim = checked((int)OcrEngine.MaxImageDimension);
        OcrScaleInfo scale = OcrScale.Compute(sourceWidth, sourceHeight, maxDim);
        try
        {
            byte[] pngBytes = EncodeForOcr(sourceImage, scale);
            OcrResult ocrResult;
            using (var stream = new InMemoryRandomAccessStream())
            {
                using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
                {
                    writer.WriteBytes(pngBytes);
                    await writer.StoreAsync();
                    await writer.FlushAsync();
                    writer.DetachStream();
                }

                stream.Seek(0);
                global::Windows.Graphics.Imaging.BitmapDecoder decoder = await global::Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
                using SoftwareBitmap softwareBitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
                ocrResult = await engine.RecognizeAsync(softwareBitmap);
            }

            var lines = new List<OcrLineData>();
            var lineTexts = new List<string>();
            foreach (OcrLine line in ocrResult.Lines)
            {
                var words = new List<OcrWordData>();
                var segments = new List<OcrSegment>();
                bool hasGeometry = false;
                foreach (OcrWord word in line.Words)
                {
                    global::Windows.Foundation.Rect r = word.BoundingRect;
                    OcrRect mapped = OcrScale.MapRectToOriginal(new OcrRect(r.X, r.Y, r.Width, r.Height), scale);
                    string wordText = word.Text ?? string.Empty;
                    words.Add(new OcrWordData(wordText, mapped));
                    segments.Add(new OcrSegment(wordText, mapped));
                    if (mapped.Width > 0.5 && mapped.Height > 0.5)
                    {
                        hasGeometry = true;
                    }
                }

                // 优先用词包围盒间隙重建行文本（修正中文逐字空格、英文被拆开的单词）；无几何信息时回退到引擎行文本。
                string rawLine = hasGeometry ? OcrLineComposer.Compose(segments) : line.Text;
                string text = OcrText.NormalizeLine(rawLine);
                if (text.Length == 0)
                {
                    continue;
                }

                double lx = double.PositiveInfinity, ly = double.PositiveInfinity, lr = double.NegativeInfinity, lb = double.NegativeInfinity;
                foreach (OcrWordData word in words)
                {
                    if (word.Rect.Width > 0.5 && word.Rect.Height > 0.5)
                    {
                        lx = Math.Min(lx, word.Rect.X);
                        ly = Math.Min(ly, word.Rect.Y);
                        lr = Math.Max(lr, word.Rect.X + word.Rect.Width);
                        lb = Math.Max(lb, word.Rect.Y + word.Rect.Height);
                    }
                }

                OcrRect lineRect = double.IsInfinity(lx) ? new OcrRect(0, 0, 0, 0) : new OcrRect(lx, ly, lr - lx, lb - ly);
                lines.Add(new OcrLineData(text, words, lineRect));
                lineTexts.Add(text);
            }

            string fullText = OcrText.JoinLines(lineTexts);
            AppLog.Info($"ocr recognized language={engineLanguage} source={sourceWidth}x{sourceHeight} target={scale.TargetWidth}x{scale.TargetHeight} scaled={scale.WasScaled} lines={lines.Count} chars={fullText.Length}");
            return new OcrRecognitionResult(true, fullText.Length == 0, fullText, lines, engineLanguage, scale, null);
        }
        catch (Exception ex)
        {
            AppLog.Error("ocr recognize failed", ex);
            return OcrRecognitionResult.Failure("OCR 识别失败：" + ex.Message, engineLanguage);
        }
    }

    /// <summary>按 OCR 目标尺寸准备位图并编码为 PNG：未超限用原图；超限时高质量等比缩小。</summary>
    private static byte[] EncodeForOcr(BitmapSource source, OcrScaleInfo scale)
    {
        BitmapSource input = source;
        if (scale.WasScaled)
        {
            var visual = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawImage(source, new Rect(0, 0, scale.TargetWidth, scale.TargetHeight));
            }

            var scaled = new RenderTargetBitmap(scale.TargetWidth, scale.TargetHeight, 96, 96, PixelFormats.Pbgra32);
            scaled.Render(visual);
            scaled.Freeze();
            input = scaled;
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(input));
        using var memory = new MemoryStream();
        encoder.Save(memory);
        return memory.ToArray();
    }
}
