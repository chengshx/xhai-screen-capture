using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Pinning;
using XhaiScreenCapture.App.Qr;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Pinning;
using XhaiScreenCapture.Core.Qr;
using XhaiScreenCapture.Core.Settings;
using ZXing;
using ZXing.Common;

namespace XhaiScreenCapture.Tests;

public class V17SettingsTests
{
    [Fact]
    public void Defaults_ForV17Fields_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;
        Assert.Equal(OcrLanguageMode.Auto, d.OcrLanguage);
        Assert.True(d.RestorePinsOnStartup);
        Assert.Equal(OcrLanguageMode.Auto, AppSettings.Default.OcrLanguage);
        Assert.True(AppSettings.Default.RestorePinsOnStartup);
    }

    [Fact]
    public void Parse_V016LegacyFile_DefaultsNewFieldsWithoutWarnings()
    {
        const string legacy = """
        {
          "settingsVersion": 2,
          "hotkey": "Alt+A",
          "saveDirectory": null,
          "autostart": false,
          "magnifier": true,
          "snap": true,
          "snapThresholdPx": 8,
          "toolbarLabels": true,
          "uiFont": "等线",
          "fileNameTemplate": "{type}_{yyyyMMdd}_{HHmmss}",
          "captureDelaySeconds": 0,
          "fullscreenHotkey": "Ctrl+Alt+A",
          "includeCursor": false,
          "hidePinsOnCapture": false,
          "historyEnabled": true,
          "copyOnSave": false,
          "autoSaveOnCopy": false,
          "mosaicStyle": "pixelate",
          "mosaicSize": "medium",
          "textSize": "large",
          "textBackground": "black",
          "watermarkEnabled": true,
          "watermarkText": "内部资料",
          "watermarkPosition": "tile",
          "watermarkOpacity": "dark",
          "fixedRegionHotkey": "Ctrl+Alt+F",
          "fixedRegion": { "x": 1, "y": 2, "width": 300, "height": 200 }
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.Equal(OcrLanguageMode.Auto, result.Settings.OcrLanguage);
        Assert.True(result.Settings.RestorePinsOnStartup);
        Assert.Equal(TextSize.Large, result.Settings.TextSize);
        Assert.True(result.Settings.WatermarkEnabled);
    }

    [Theory]
    [InlineData("auto", OcrLanguageMode.Auto)]
    [InlineData("AUTO", OcrLanguageMode.Auto)]
    [InlineData("zh-Hans-CN", OcrLanguageMode.ChineseSimplified)]
    [InlineData("zh-hans-cn", OcrLanguageMode.ChineseSimplified)]
    [InlineData("en-US", OcrLanguageMode.English)]
    [InlineData("EN-us", OcrLanguageMode.English)]
    public void Parse_OcrLanguage_Valid(string raw, OcrLanguageMode expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "ocrLanguage": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.OcrLanguage);
    }

    [Theory]
    [InlineData("\"fr-FR\"")]
    [InlineData("\"zh\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("true")]
    public void Parse_OcrLanguage_InvalidFallsBackAutoWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "ocrLanguage": {{raw}} }""");
        Assert.Equal(OcrLanguageMode.Auto, result.Settings.OcrLanguage);
        Assert.Contains(result.Warnings, w => w.Contains("ocrLanguage", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("true", true, false)]
    [InlineData("false", false, false)]
    [InlineData("1", true, true)]
    [InlineData("\"false\"", true, true)]
    [InlineData("null", true, true)]
    public void Parse_RestorePinsOnStartup_BooleanOrDefaultWithWarning(string raw, bool expected, bool expectWarning)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "restorePinsOnStartup": {{raw}} }""");
        Assert.Equal(expected, result.Settings.RestorePinsOnStartup);
        Assert.Equal(expectWarning, result.Warnings.Any(w => w.Contains("restorePinsOnStartup", StringComparison.Ordinal)));
    }

    [Fact]
    public void Serialize_AndParse_RoundTripsOcrLanguageAndRestorePins()
    {
        var settings = new AppSettings { OcrLanguage = OcrLanguageMode.English, RestorePinsOnStartup = false };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"ocrLanguage\": \"en-US\"", json);
        Assert.Contains("\"restorePinsOnStartup\": false", json);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(OcrLanguageMode.English, parsed.Settings.OcrLanguage);
        Assert.False(parsed.Settings.RestorePinsOnStartup);

        string defaultJson = SettingsCodec.Serialize(AppSettings.Default);
        Assert.Contains("\"ocrLanguage\": \"auto\"", defaultJson);
        Assert.Contains("\"restorePinsOnStartup\": true", defaultJson);

        string invalidModel = SettingsCodec.Serialize(new AppSettings { OcrLanguage = (OcrLanguageMode)99 });
        Assert.Contains("\"ocrLanguage\": \"auto\"", invalidModel);
    }
}

public class V17OcrLanguageTests
{
    [Theory]
    [InlineData(OcrLanguageMode.Auto, "auto")]
    [InlineData(OcrLanguageMode.ChineseSimplified, "zh-Hans-CN")]
    [InlineData(OcrLanguageMode.English, "en-US")]
    public void Modes_ToSettingsValue(OcrLanguageMode mode, string expected)
    {
        Assert.Equal(expected, OcrLanguageModes.ToSettingsValue(mode));
    }

    [Theory]
    [InlineData("auto", OcrLanguageMode.Auto)]
    [InlineData("zh-Hans-CN", OcrLanguageMode.ChineseSimplified)]
    [InlineData("zh-hans-cn", OcrLanguageMode.ChineseSimplified)]
    [InlineData("chinese", OcrLanguageMode.ChineseSimplified)]
    [InlineData("en-US", OcrLanguageMode.English)]
    [InlineData("en", OcrLanguageMode.English)]
    [InlineData("english", OcrLanguageMode.English)]
    public void Modes_TryParse_Valid(string raw, OcrLanguageMode expected)
    {
        Assert.True(OcrLanguageModes.TryParse(raw, out OcrLanguageMode mode));
        Assert.Equal(expected, mode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("fr-FR")]
    [InlineData("zh-Hant-TW")]
    [InlineData("jp")]
    public void Modes_TryParse_Invalid(string? raw)
    {
        Assert.False(OcrLanguageModes.TryParse(raw, out OcrLanguageMode mode));
        Assert.Equal(OcrLanguageMode.Auto, mode);
    }

    [Fact]
    public void Planner_AutoPrefersChineseThenEnglish_AndErrorsWhenNone()
    {
        OcrLanguageSelection zhEn = OcrLanguagePlanner.Select(OcrLanguageMode.Auto, new[] { "en-US", "zh-Hans-CN" });
        Assert.True(zhEn.Success);
        Assert.Equal("zh-Hans-CN", zhEn.SelectedLanguageTag);
        Assert.False(zhEn.UsedFallback);
        Assert.Null(zhEn.FallbackNotice);

        OcrLanguageSelection enOnly = OcrLanguagePlanner.Select(OcrLanguageMode.Auto, new[] { "en-US" });
        Assert.True(enOnly.Success);
        Assert.Equal("en-US", enOnly.SelectedLanguageTag);
        Assert.False(enOnly.UsedFallback);

        OcrLanguageSelection none = OcrLanguagePlanner.Select(OcrLanguageMode.Auto, new[] { "ja-JP" });
        Assert.False(none.Success);
        Assert.Equal(string.Empty, none.SelectedLanguageTag);
        Assert.NotNull(none.Error);
        Assert.Contains("OCR", none.Error);
    }

    [Fact]
    public void Planner_ExplicitLanguage_SelectsWhenInstalled()
    {
        OcrLanguageSelection zh = OcrLanguagePlanner.Select(OcrLanguageMode.ChineseSimplified, new[] { "en-US", "zh-Hans-CN" });
        Assert.True(zh.Success);
        Assert.Equal("zh-Hans-CN", zh.SelectedLanguageTag);
        Assert.False(zh.UsedFallback);

        OcrLanguageSelection en = OcrLanguagePlanner.Select(OcrLanguageMode.English, new[] { "en-US", "zh-Hans-CN" });
        Assert.True(en.Success);
        Assert.Equal("en-US", en.SelectedLanguageTag);
        Assert.False(en.UsedFallback);

        // 标签匹配忽略大小写/空白
        OcrLanguageSelection caseInsensitive = OcrLanguagePlanner.Select(OcrLanguageMode.English, new[] { "  EN-us " });
        Assert.True(caseInsensitive.Success);
        Assert.Equal("en-US", caseInsensitive.SelectedLanguageTag);
    }

    [Fact]
    public void Planner_ExplicitLanguageMissing_FallsBackToAutoWithNotice()
    {
        OcrLanguageSelection zhMissing = OcrLanguagePlanner.Select(OcrLanguageMode.ChineseSimplified, new[] { "en-US" });
        Assert.True(zhMissing.Success);
        Assert.True(zhMissing.UsedFallback);
        Assert.Equal("en-US", zhMissing.SelectedLanguageTag);
        Assert.NotNull(zhMissing.FallbackNotice);
        Assert.Contains("简体中文", zhMissing.FallbackNotice);
        Assert.Contains("en-US", zhMissing.FallbackNotice);

        OcrLanguageSelection enMissing = OcrLanguagePlanner.Select(OcrLanguageMode.English, new[] { "zh-Hans-CN" });
        Assert.True(enMissing.Success);
        Assert.True(enMissing.UsedFallback);
        Assert.Equal("zh-Hans-CN", enMissing.SelectedLanguageTag);
        Assert.NotNull(enMissing.FallbackNotice);
        Assert.Contains("英文", enMissing.FallbackNotice);
    }

    [Fact]
    public void Planner_ExplicitMissingAndNoAutoAvailable_FailsWithNoticeReason()
    {
        OcrLanguageSelection result = OcrLanguagePlanner.Select(OcrLanguageMode.English, new[] { "ja-JP" });
        Assert.False(result.Success);
        Assert.True(result.UsedFallback);
        Assert.NotNull(result.Error);
        Assert.Contains("英文", result.Error);
        Assert.Contains("ja-JP", result.Error);

        OcrLanguageSelection nullAvailable = OcrLanguagePlanner.Select(OcrLanguageMode.Auto, null);
        Assert.False(nullAvailable.Success);
        Assert.Contains("OCR", nullAvailable.Error);
    }

    [Fact]
    public void OcrText_LineNormalization_HandlesMultilineCopyData()
    {
        string joined = OcrText.JoinLines(new[] { "第一行 ", "  ", "Second line\n", "" });
        Assert.Equal("第一行\nSecond line", joined);
        Assert.Equal(2, joined.Split('\n').Length);
        Assert.Equal("单行", OcrText.NormalizeLine("  单行 \r\n"));
    }
}

public class V17QrTests
{
    [Theory]
    [InlineData("https://example.com/path?q=1", true)]
    [InlineData("http://example.com", true)]
    [InlineData("  HTTPS://Example.COM/a  ", true)]
    [InlineData("http://localhost:8080/x", true)]
    [InlineData("ftp://example.com/file", false)]
    [InlineData("file:///C:/tmp/a.txt", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("mailto:user@example.com", false)]
    [InlineData("example.com", false)]
    [InlineData("https://", false)]
    [InlineData("http:///path", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    public void QrContents_IsHttpUrl(string? content, bool expected)
    {
        Assert.Equal(expected, QrContents.IsHttpUrl(content));
    }

    [Fact]
    public void QrContents_DeduplicateAndJoin()
    {
        IReadOnlyList<string> unique = QrContents.Deduplicate(new[] { "a", "b", "a", " ", "", "c", "b" });
        Assert.Equal(new[] { "a", "b", "c" }, unique.ToArray());
        Assert.Equal("a\nb\nc", QrContents.JoinForCopy(unique));
        Assert.Equal(string.Empty, QrContents.JoinForCopy(Array.Empty<string>()));
        Assert.Empty(QrContents.Deduplicate(null));
    }

    private static BitmapSource MakeBarcodeBitmap(string content, BarcodeFormat format, int width = 360, int height = 200, int margin = 6)
    {
        var hints = new Dictionary<EncodeHintType, object>
        {
            [EncodeHintType.CHARACTER_SET] = "UTF-8",
            [EncodeHintType.MARGIN] = margin,
        };
        BitMatrix matrix = new MultiFormatWriter().encode(content, format, width, height, hints);
        int w = matrix.Width;
        int h = matrix.Height;
        var bgra = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                byte value = matrix[x, y] ? (byte)0 : (byte)255;
                int i = (y * w + x) * 4;
                bgra[i] = value;
                bgra[i + 1] = value;
                bgra[i + 2] = value;
                bgra[i + 3] = 255;
            }
        }

        BitmapSource bitmap = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, bgra, w * 4);
        bitmap.Freeze();
        return bitmap;
    }

    private static BitmapSource MakeMultiQrBitmap(string[] contents)
    {
        // 两个 QR 并排放在一张白底图上（间距充足），用于多码解码验证。
        const int cell = 260;
        const int gap = 60;
        int width = cell * contents.Length + gap * (contents.Length + 1);
        int height = cell + gap * 2;
        var bgra = new byte[width * height * 4];
        for (int i = 0; i < bgra.Length; i += 4)
        {
            bgra[i] = 255;
            bgra[i + 1] = 255;
            bgra[i + 2] = 255;
            bgra[i + 3] = 255;
        }

        for (int n = 0; n < contents.Length; n++)
        {
            var hints = new Dictionary<EncodeHintType, object>
            {
                [EncodeHintType.CHARACTER_SET] = "UTF-8",
                [EncodeHintType.MARGIN] = 4,
            };
            BitMatrix matrix = new MultiFormatWriter().encode(contents[n], BarcodeFormat.QR_CODE, cell, cell, hints);
            int offsetX = gap + n * (cell + gap);
            int offsetY = gap;
            for (int y = 0; y < matrix.Height && y < cell; y++)
            {
                for (int x = 0; x < matrix.Width && x < cell; x++)
                {
                    if (matrix[x, y])
                    {
                        int dst = ((offsetY + y) * width + offsetX + x) * 4;
                        bgra[dst] = 0;
                        bgra[dst + 1] = 0;
                        bgra[dst + 2] = 0;
                        bgra[dst + 3] = 255;
                    }
                }
            }
        }

        BitmapSource bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bgra, width * 4);
        bitmap.Freeze();
        return bitmap;
    }

    [Fact]
    public void Decode_QrCode_UrlAndChineseContent()
    {
        StaRunner.Run(() =>
        {
            BitmapSource urlImage = MakeBarcodeBitmap("https://example.com/v17?x=1", BarcodeFormat.QR_CODE);
            QrDecodeResult urlResult = QrDecoderService.Decode(urlImage);
            Assert.True(urlResult.Success);
            Assert.False(urlResult.NoCode);
            Assert.Contains("https://example.com/v17?x=1", urlResult.Contents);

            BitmapSource chineseImage = MakeBarcodeBitmap("便捷截屏小工具 v0.17 识别", BarcodeFormat.QR_CODE);
            QrDecodeResult chineseResult = QrDecoderService.Decode(chineseImage);
            Assert.True(chineseResult.Success);
            Assert.Contains("便捷截屏小工具 v0.17 识别", chineseResult.Contents);
        });
    }

    [Fact]
    public void Decode_Ean13_And_Code128()
    {
        StaRunner.Run(() =>
        {
            BitmapSource ean = MakeBarcodeBitmap("5901234123457", BarcodeFormat.EAN_13, width: 380, height: 180);
            QrDecodeResult eanResult = QrDecoderService.Decode(ean);
            Assert.True(eanResult.Success);
            Assert.Contains("5901234123457", eanResult.Contents);

            BitmapSource code128 = MakeBarcodeBitmap("ABC-12345", BarcodeFormat.CODE_128, width: 420, height: 160);
            QrDecodeResult code128Result = QrDecoderService.Decode(code128);
            Assert.True(code128Result.Success);
            Assert.Contains("ABC-12345", code128Result.Contents);
        });
    }

    [Fact]
    public void Decode_MultipleQrCodes_ReturnsAll()
    {
        StaRunner.Run(() =>
        {
            BitmapSource multi = MakeMultiQrBitmap(new[] { "https://example.com/a", "https://example.com/b" });
            QrDecodeResult result = QrDecoderService.Decode(multi);
            Assert.True(result.Success);
            Assert.Equal(2, result.Contents.Count);
            Assert.Contains("https://example.com/a", result.Contents);
            Assert.Contains("https://example.com/b", result.Contents);
        });
    }

    [Fact]
    public void Decode_NoCodeImage_ReturnsSuccessWithNoCode()
    {
        StaRunner.Run(() =>
        {
            BitmapSource white = TestPixels.MakeWhite(320, 200);
            QrDecodeResult result = QrDecoderService.Decode(white);
            Assert.True(result.Success);
            Assert.True(result.NoCode);
            Assert.Empty(result.Contents);
            Assert.Null(result.ErrorMessage);

            BitmapSource noise = TestPixels.MakeSource(200, 120, (x, y) => ((byte)(x * 37 % 256), (byte)(y * 53 % 256), (byte)((x + y) * 11 % 256)));
            QrDecodeResult noiseResult = QrDecoderService.Decode(noise);
            Assert.True(noiseResult.Success);
            Assert.True(noiseResult.NoCode);
        });
    }
}

public class V17PinLogicTests
{
    private static byte[] MakeFourPixelImage(out int width, out int height)
    {
        // 2×2 像素：A B / C D，每像素 BGRA 4 字节，R 通道用于识别像素。
        width = 2;
        height = 2;
        return new byte[]
        {
            // A (0,0): B=10 G=0 R=1 A=255
            10, 0, 1, 255,
            // B (1,0): B=20 G=0 R=2 A=255
            20, 0, 2, 255,
            // C (0,1): B=30 G=0 R=3 A=255
            30, 0, 3, 255,
            // D (1,1): B=40 G=0 R=4 A=128
            40, 0, 4, 128,
        };
    }

    private static byte PixelRed(byte[] bgra, int width, int x, int y) => bgra[(y * width + x) * 4 + 2];

    [Theory]
    [InlineData(PinTransformKind.RotateRight90, 2, 2)]
    [InlineData(PinTransformKind.RotateLeft90, 2, 2)]
    [InlineData(PinTransformKind.FlipHorizontal, 2, 2)]
    [InlineData(PinTransformKind.FlipVertical, 2, 2)]
    public void TransformSize_BasicAndInvalid(PinTransformKind kind, int newWidth, int newHeight)
    {
        Assert.Equal((newWidth, newHeight), PinImageTransform.GetTransformedSize(2, 2, kind));
        (int, int) expectedNonSquare = kind is PinTransformKind.RotateRight90 or PinTransformKind.RotateLeft90 ? (5, 2) : (2, 5);
        Assert.Equal(expectedNonSquare, PinImageTransform.GetTransformedSize(2, 5, kind));
        Assert.Throws<ArgumentOutOfRangeException>(() => PinImageTransform.GetTransformedSize(0, 2, kind));
    }

    [Fact]
    public void Transform_RotateRightAndLeft_PixelMappings()
    {
        byte[] src = MakeFourPixelImage(out int w, out int h);

        // 顺时针 90°：C A / D B（A→右上、B→右下、C→左上、D→左下），尺寸仍 2×2。
        byte[] right = PinImageTransform.TransformBgra(src, w, h, PinTransformKind.RotateRight90);
        Assert.Equal(2, PinImageTransform.GetTransformedSize(w, h, PinTransformKind.RotateRight90).Width);
        Assert.Equal(3, PixelRed(right, 2, 0, 0)); // C
        Assert.Equal(1, PixelRed(right, 2, 1, 0)); // A
        Assert.Equal(4, PixelRed(right, 2, 0, 1)); // D
        Assert.Equal(2, PixelRed(right, 2, 1, 1)); // B
        Assert.Equal(128, right[(1 * 2 + 0) * 4 + 3]); // D alpha 保留

        // 逆时针 90°：B D / A C
        byte[] left = PinImageTransform.TransformBgra(src, w, h, PinTransformKind.RotateLeft90);
        Assert.Equal(2, PixelRed(left, 2, 0, 0));
        Assert.Equal(4, PixelRed(left, 2, 1, 0));
        Assert.Equal(1, PixelRed(left, 2, 0, 1));
        Assert.Equal(3, PixelRed(left, 2, 1, 1));

        // 顺时针两次 = 180°（D C / B A）
        byte[] twice = PinImageTransform.TransformBgra(right, 2, 2, PinTransformKind.RotateRight90);
        Assert.Equal(4, PixelRed(twice, 2, 0, 0));
        Assert.Equal(3, PixelRed(twice, 2, 1, 0));
        Assert.Equal(2, PixelRed(twice, 2, 0, 1));
        Assert.Equal(1, PixelRed(twice, 2, 1, 1));
    }

    [Fact]
    public void Transform_NonSquare_RotateSwapsDimensions_AndFlipMappings()
    {
        // 3×1 行像素 R=1,2,3：
        byte[] src = new byte[3 * 1 * 4];
        for (int x = 0; x < 3; x++)
        {
            src[x * 4] = 0;
            src[x * 4 + 2] = (byte)(x + 1);
            src[x * 4 + 3] = 255;
        }

        byte[] right = PinImageTransform.TransformBgra(src, 3, 1, PinTransformKind.RotateRight90);
        Assert.Equal((1, 3), PinImageTransform.GetTransformedSize(3, 1, PinTransformKind.RotateRight90));
        Assert.Equal(1, PixelRed(right, 1, 0, 0));
        Assert.Equal(2, PixelRed(right, 1, 0, 1));
        Assert.Equal(3, PixelRed(right, 1, 0, 2));

        byte[] left = PinImageTransform.TransformBgra(src, 3, 1, PinTransformKind.RotateLeft90);
        Assert.Equal(3, PixelRed(left, 1, 0, 0));
        Assert.Equal(2, PixelRed(left, 1, 0, 1));
        Assert.Equal(1, PixelRed(left, 1, 0, 2));

        byte[] horizontal = PinImageTransform.TransformBgra(src, 3, 1, PinTransformKind.FlipHorizontal);
        Assert.Equal(3, PixelRed(horizontal, 3, 0, 0));
        Assert.Equal(2, PixelRed(horizontal, 3, 1, 0));
        Assert.Equal(1, PixelRed(horizontal, 3, 2, 0));

        byte[] src2x2 = MakeFourPixelImage(out int w, out int h);
        byte[] vertical = PinImageTransform.TransformBgra(src2x2, w, h, PinTransformKind.FlipVertical);
        Assert.Equal(3, PixelRed(vertical, 2, 0, 0));
        Assert.Equal(4, PixelRed(vertical, 2, 1, 0));
        Assert.Equal(1, PixelRed(vertical, 2, 0, 1));
        Assert.Equal(2, PixelRed(vertical, 2, 1, 1));

        byte[] flipH = PinImageTransform.TransformBgra(src2x2, w, h, PinTransformKind.FlipHorizontal);
        Assert.Equal(2, PixelRed(flipH, 2, 0, 0));
        Assert.Equal(1, PixelRed(flipH, 2, 1, 0));
        Assert.Equal(4, PixelRed(flipH, 2, 0, 1));
        Assert.Equal(3, PixelRed(flipH, 2, 1, 1));
    }

    [Fact]
    public void Transform_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => PinImageTransform.TransformBgra(null!, 2, 2, PinTransformKind.FlipHorizontal));
        Assert.Throws<ArgumentException>(() => PinImageTransform.TransformBgra(new byte[4], 2, 2, PinTransformKind.FlipVertical));
        Assert.Throws<ArgumentOutOfRangeException>(() => PinImageTransform.TransformBgra(new byte[16], 0, 2, PinTransformKind.FlipVertical));
    }

    [Fact]
    public void ClickThroughStyle_TogglesTransparentBitWithoutTouchingOtherBits_AndNotPersisted()
    {
        const long original = 0x00080000L | 0x00000080L; // WS_EX_LAYERED | WS_EX_TOOLWINDOW
        long enabled = PinWindowStyles.SetClickThrough(original, true);
        Assert.True(PinWindowStyles.IsClickThrough(enabled));
        Assert.Equal(original | PinWindowStyles.WsExTransparent, enabled);
        long disabled = PinWindowStyles.SetClickThrough(enabled, false);
        Assert.False(PinWindowStyles.IsClickThrough(disabled));
        Assert.Equal(original, disabled);
        Assert.Equal(original, PinWindowStyles.SetClickThrough(original, false));
        Assert.True(PinWindowStyles.IsClickThrough(PinWindowStyles.SetClickThrough(long.MaxValue, true)));
        Assert.False(PinWindowStyles.IsClickThrough(PinWindowStyles.SetClickThrough(0, false)));

        // 穿透状态不持久化：索引字段只有位置/缩放/透明度，不包含 clickThrough。
        string json = PinStateCodec.Serialize(new[] { new PinState(1, "a.png", new PixelRect(0, 0, 10, 10), 1.0, 1.0) });
        Assert.DoesNotContain("click", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("transparent", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StateCodec_RoundTripsMultiplePins()
    {
        var states = new[]
        {
            new PinState(1, "pin_1_abcd.png", new PixelRect(10, 20, 300, 200), 1.5, 0.8),
            new PinState(3, "pin_3_ef01.png", new PixelRect(-100, 50, 120, 240), 0.5, 1.0),
        };
        string json = PinStateCodec.Serialize(states);
        PinIndexParseResult parsed = PinStateCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(2, parsed.Pins.Count);
        Assert.Equal(states[0], parsed.Pins[0]);
        Assert.Equal(states[1], parsed.Pins[1]);
        Assert.Contains("\"version\": 1", json);
        Assert.Contains("\"file\": \"pin_1_abcd.png\"", json);
    }

    [Fact]
    public void StateCodec_InvalidJsonOrVersion_ReturnsEmptyWithWarning()
    {
        foreach (string raw in new[] { "{broken", "[]", "{}", """{"version":2,"pins":[]}""", """{"version":1,"pins":"x"}""", """{"version":"1","pins":[]}""" })
        {
            PinIndexParseResult result = PinStateCodec.Parse(raw);
            Assert.Empty(result.Pins);
            Assert.NotEmpty(result.Warnings);
        }

        Assert.Empty(PinStateCodec.Parse(null).Pins);
        Assert.Empty(PinStateCodec.Parse("   ").Pins);
        Assert.Empty(PinStateCodec.Parse("").Warnings);
    }

    [Fact]
    public void StateCodec_SkipsBadEntries_AndClampsZoomOpacityWithWarnings()
    {
        const string json = """
        {
          "version": 1,
          "pins": [
            { "id": 1, "file": "ok.png", "x": 1, "y": 2, "width": 30, "height": 40, "zoom": 1.25, "opacity": 0.75 },
            { "id": 2, "file": "../evil.png", "x": 1, "y": 2, "width": 30, "height": 40, "zoom": 1.0, "opacity": 1.0 },
            { "id": 3, "file": "zero.png", "x": 1, "y": 2, "width": 0, "height": 40, "zoom": 1.0, "opacity": 1.0 },
            { "id": 4, "file": "badzoom.png", "x": 1, "y": 2, "width": 30, "height": 40, "zoom": 99.0, "opacity": -2.0 },
            { "id": 5, "file": "missing.png", "x": 1, "y": 2, "width": 30 },
            "not-an-object",
            { "id": 6, "file": "dup.png", "x": 1, "y": 2, "width": 30, "height": 40, "zoom": 1.0, "opacity": 1.0 },
            { "id": 6, "file": "dup2.png", "x": 1, "y": 2, "width": 30, "height": 40, "zoom": 1.0, "opacity": 1.0 }
          ]
        }
        """;
        PinIndexParseResult result = PinStateCodec.Parse(json);
        Assert.Equal(new[] { 1, 4, 6 }, result.Pins.Select(p => p.Id).ToArray());
        PinState first = result.Pins[0];
        Assert.Equal(new PixelRect(1, 2, 30, 40), first.Bounds);
        Assert.Equal(1.25, first.Zoom);
        Assert.Equal(0.75, first.Opacity);
        PinState clamped = result.Pins[1];
        Assert.Equal(8.0, clamped.Zoom);
        Assert.Equal(0.3, clamped.Opacity);
        Assert.True(result.Warnings.Count >= 7);
        Assert.Contains(result.Warnings, w => w.Contains("pins[2]"));
        Assert.Contains(result.Warnings, w => w.Contains("zoom=99"));
        Assert.Contains(result.Warnings, w => w.Contains("opacity=-2"));
        Assert.Contains(result.Warnings, w => w.Contains("重复"));
    }

    [Fact]
    public void StateStore_SaveLoad_ReplacesStaleFiles_AndClear()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v17-pins-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new PinStateStore(dir);
            store.Save(new[]
            {
                new PinSnapshot(1, new PixelRect(10, 20, 100, 80), 1.0, 0.9, new byte[] { 1, 2, 3, 4 }),
                new PinSnapshot(2, new PixelRect(200, 100, 50, 60), 2.0, 0.5, new byte[] { 5, 6, 7 }),
            });
            Assert.True(File.Exists(store.IndexPath));
            Assert.Equal(2, Directory.GetFiles(dir, "*.png").Length);

            PinStoreLoadResult loaded = store.Load();
            Assert.Empty(loaded.Warnings);
            Assert.Equal(2, loaded.Pins.Count);
            Assert.Equal(new PixelRect(10, 20, 100, 80), loaded.Pins[0].Bounds);
            Assert.Equal(1.0, loaded.Pins[0].Zoom);
            Assert.Equal(0.9, loaded.Pins[0].Opacity);
            Assert.Equal(new byte[] { 1, 2, 3, 4 }, loaded.Pins[0].PngBytes);
            Assert.Equal(2.0, loaded.Pins[1].Zoom);
            Assert.Equal(0.5, loaded.Pins[1].Opacity);
            string[] firstFiles = Directory.GetFiles(dir, "*.png").Select(Path.GetFileName).ToArray()!;

            // 再次保存只保留一个贴图并清理旧 PNG
            store.Save(new[] { new PinSnapshot(2, new PixelRect(250, 150, 50, 60), 1.5, 1.0, new byte[] { 9, 8 }) });
            string[] secondFiles = Directory.GetFiles(dir, "*.png").Select(Path.GetFileName).ToArray()!;
            Assert.Single(secondFiles);
            Assert.DoesNotContain(secondFiles[0], firstFiles);
            PinStoreLoadResult loaded2 = store.Load();
            Assert.Single(loaded2.Pins);
            Assert.Equal(2, loaded2.Pins[0].Id);
            Assert.Equal(1.5, loaded2.Pins[0].Zoom);
            Assert.Equal(1.0, loaded2.Pins[0].Opacity);

            store.Clear();
            Assert.False(File.Exists(store.IndexPath));
            Assert.Empty(Directory.GetFiles(dir, "*.png"));
            Assert.Empty(store.Load().Pins);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void StateStore_MissingImageAndCorruptIndex_Tolerant()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v17-pins-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new PinStateStore(dir);
            store.Save(new[]
            {
                new PinSnapshot(1, new PixelRect(0, 0, 100, 100), 1.0, 1.0, new byte[] { 1, 2 }),
                new PinSnapshot(2, new PixelRect(0, 0, 100, 100), 1.0, 1.0, new byte[] { 3, 4 }),
            });
            PinStoreLoadResult before = store.Load();
            Assert.Equal(2, before.Pins.Count);
            string secondFile = before.Pins[1].File;
            File.Delete(Path.Combine(dir, secondFile));

            PinStoreLoadResult missing = store.Load();
            Assert.Single(missing.Pins);
            Assert.Equal(1, missing.Pins[0].Id);
            Assert.Contains(missing.Warnings, w => w.Contains("缺失") && w.Contains(secondFile));

            File.WriteAllText(store.IndexPath, "{broken-json");
            PinStoreLoadResult corrupt = store.Load();
            Assert.Empty(corrupt.Pins);
            Assert.NotEmpty(corrupt.Warnings);

            File.Delete(store.IndexPath);
            Assert.Empty(store.Load().Pins);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void StateStore_EmptySave_ClearsOldPngs()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v17-pins-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new PinStateStore(dir);
            store.Save(new[] { new PinSnapshot(1, new PixelRect(0, 0, 10, 10), 1.0, 1.0, new byte[] { 1 }) });
            Assert.Single(Directory.GetFiles(dir, "*.png"));
            store.Save(Array.Empty<PinSnapshot>());
            Assert.Empty(Directory.GetFiles(dir, "*.png"));
            PinStoreLoadResult empty = store.Load();
            Assert.Empty(empty.Pins);
            Assert.Empty(empty.Warnings);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }
}
