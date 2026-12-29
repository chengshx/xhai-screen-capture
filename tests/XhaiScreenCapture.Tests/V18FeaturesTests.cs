using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SixLabors.ImageSharp.PixelFormats;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

public class V18SettingsTests
{
    [Fact]
    public void Defaults_ForV18Fields_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;
        Assert.Equal(SaveFormat.Png, d.SaveFormat);
        Assert.Equal(ImageQuality.Medium, d.ImageQuality);
        Assert.Equal("Ctrl+Alt+S", d.CaptureSaveHotkey);
        Assert.Equal("Ctrl+Alt+P", d.CapturePinHotkey);
        Assert.Equal("Ctrl+Alt+O", d.CaptureOcrHotkey);
        Assert.Equal("Ctrl+Alt+S", AppSettings.DefaultCaptureSaveHotkey);
        Assert.Equal("Ctrl+Alt+P", AppSettings.DefaultCapturePinHotkey);
        Assert.Equal("Ctrl+Alt+O", AppSettings.DefaultCaptureOcrHotkey);
        Assert.Equal("png", SaveFormats.ToSettingsValue(SaveFormat.Png));
        Assert.Equal("medium", ImageQualities.ToSettingsValue(ImageQuality.Medium));
    }

    [Theory]
    [InlineData("png", SaveFormat.Png)]
    [InlineData("PNG", SaveFormat.Png)]
    [InlineData("jpg", SaveFormat.Jpg)]
    [InlineData("JPG", SaveFormat.Jpg)]
    [InlineData("webp", SaveFormat.Webp)]
    [InlineData("WebP", SaveFormat.Webp)]
    [InlineData(" webp ", SaveFormat.Webp)]
    public void SaveFormats_TryParse_ValidValues(string raw, SaveFormat expected)
    {
        Assert.True(SaveFormats.TryParse(raw, out SaveFormat parsed));
        Assert.Equal(expected, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("gif")]
    [InlineData("jpeg")]
    [InlineData("bmp")]
    [InlineData("webp2")]
    public void SaveFormats_TryParse_InvalidValues(string? raw)
    {
        Assert.False(SaveFormats.TryParse(raw, out SaveFormat parsed));
        Assert.Equal(SaveFormat.Png, parsed);
    }

    [Theory]
    [InlineData(SaveFormat.Png, "png", "PNG", ".png", "PNG 图片 (*.png)|*.png")]
    [InlineData(SaveFormat.Jpg, "jpg", "JPG", ".jpg", "JPG 图片 (*.jpg)|*.jpg")]
    [InlineData(SaveFormat.Webp, "webp", "WebP", ".webp", "WebP 图片 (*.webp)|*.webp")]
    public void SaveFormats_NamesExtensionsAndFilters(SaveFormat format, string value, string display, string extension, string filter)
    {
        Assert.Equal(value, SaveFormats.ToSettingsValue(format));
        Assert.Equal(display, SaveFormats.GetDisplayName(format));
        Assert.Equal(extension, SaveFormats.GetExtension(format));
        Assert.Equal(filter, SaveFormats.GetDialogFilter(format));
        Assert.Equal(3, SaveFormats.All.Count);
    }

    [Theory]
    [InlineData("low", ImageQuality.Low, 65)]
    [InlineData("LOW", ImageQuality.Low, 65)]
    [InlineData("medium", ImageQuality.Medium, 80)]
    [InlineData("Medium", ImageQuality.Medium, 80)]
    [InlineData("high", ImageQuality.High, 92)]
    [InlineData(" HIGH ", ImageQuality.High, 92)]
    public void ImageQualities_TryParseAndLevels(string raw, ImageQuality expected, int level)
    {
        Assert.True(ImageQualities.TryParse(raw, out ImageQuality parsed));
        Assert.Equal(expected, parsed);
        Assert.Equal(level, ImageQualities.GetLevel(expected));
        Assert.Equal(3, ImageQualities.All.Count);
    }

    [Fact]
    public void ImageQualities_DisplayNamesAndLevelConstants()
    {
        Assert.Equal("低", ImageQualities.GetDisplayName(ImageQuality.Low));
        Assert.Equal("中", ImageQualities.GetDisplayName(ImageQuality.Medium));
        Assert.Equal("高", ImageQualities.GetDisplayName(ImageQuality.High));
        Assert.Equal(65, ImageQualities.LowLevel);
        Assert.Equal(80, ImageQualities.MediumLevel);
        Assert.Equal(92, ImageQualities.HighLevel);
    }

    [Theory]
    [InlineData("ultra")]
    [InlineData("")]
    [InlineData("best")]
    [InlineData(null)]
    public void ImageQualities_TryParse_Invalid(string? raw)
    {
        Assert.False(ImageQualities.TryParse(raw, out ImageQuality parsed));
        Assert.Equal(ImageQuality.Medium, parsed);
    }

    [Fact]
    public void Parse_V017LegacyFile_WithoutV18Fields_UsesDefaultsWithoutWarnings()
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
          "fixedRegionHotkey": "Ctrl+Alt+F",
          "includeCursor": false,
          "hidePinsOnCapture": false,
          "historyEnabled": true,
          "copyOnSave": false,
          "autoSaveOnCopy": false,
          "mosaicStyle": "pixelate",
          "mosaicSize": "medium",
          "textSize": "medium",
          "textBackground": "none",
          "watermarkEnabled": false,
          "watermarkText": "便捷截屏小工具",
          "watermarkPosition": "bottom-right",
          "watermarkOpacity": "medium",
          "ocrLanguage": "auto",
          "restorePinsOnStartup": true,
          "fixedRegion": null
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.Equal(SaveFormat.Png, result.Settings.SaveFormat);
        Assert.Equal(ImageQuality.Medium, result.Settings.ImageQuality);
        Assert.Equal("Ctrl+Alt+S", result.Settings.CaptureSaveHotkey);
        Assert.Equal("Ctrl+Alt+P", result.Settings.CapturePinHotkey);
        Assert.Equal("Ctrl+Alt+O", result.Settings.CaptureOcrHotkey);
    }

    [Theory]
    [InlineData("png", SaveFormat.Png)]
    [InlineData("JPG", SaveFormat.Jpg)]
    [InlineData("webp", SaveFormat.Webp)]
    public void Parse_SaveFormat_Valid(string raw, SaveFormat expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "saveFormat": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.SaveFormat);
    }

    [Theory]
    [InlineData("\"gif\"")]
    [InlineData("\"jpeg\"")]
    [InlineData("123")]
    [InlineData("null")]
    [InlineData("true")]
    public void Parse_SaveFormat_Invalid_FallsBackToPngWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "saveFormat": {{jsonValue}} }""");
        Assert.Equal(SaveFormat.Png, result.Settings.SaveFormat);
        Assert.Contains(result.Warnings, warning => warning.Contains("saveFormat", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("low", ImageQuality.Low)]
    [InlineData("MEDIUM", ImageQuality.Medium)]
    [InlineData("high", ImageQuality.High)]
    public void Parse_ImageQuality_Valid(string raw, ImageQuality expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "imageQuality": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.ImageQuality);
    }

    [Theory]
    [InlineData("\"ultra\"")]
    [InlineData("\"\"")]
    [InlineData("80")]
    [InlineData("null")]
    public void Parse_ImageQuality_Invalid_FallsBackToMediumWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "imageQuality": {{jsonValue}} }""");
        Assert.Equal(ImageQuality.Medium, result.Settings.ImageQuality);
        Assert.Contains(result.Warnings, warning => warning.Contains("imageQuality", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_QuickHotkeys_EmptyMeansDisabled_ValidNormalized_InvalidFallsBackWithWarning()
    {
        SettingsParseResult disabled = SettingsCodec.Parse("""
        { "captureSaveHotkey": "", "capturePinHotkey": "   ", "captureOcrHotkey": "ctrl+shift+o" }
        """);
        Assert.Empty(disabled.Warnings);
        Assert.Equal(string.Empty, disabled.Settings.CaptureSaveHotkey);
        Assert.Equal(string.Empty, disabled.Settings.CapturePinHotkey);
        Assert.Equal("Ctrl+Shift+O", disabled.Settings.CaptureOcrHotkey);

        SettingsParseResult invalid = SettingsCodec.Parse("""
        { "captureSaveHotkey": "Ctrl+Alt+???", "capturePinHotkey": 42, "captureOcrHotkey": "Ctrl+Alt+O" }
        """);
        Assert.Equal("Ctrl+Alt+S", invalid.Settings.CaptureSaveHotkey);
        Assert.Equal("Ctrl+Alt+P", invalid.Settings.CapturePinHotkey);
        Assert.Equal("Ctrl+Alt+O", invalid.Settings.CaptureOcrHotkey);
        Assert.Contains(invalid.Warnings, warning => warning.Contains("captureSaveHotkey", StringComparison.Ordinal));
        Assert.Contains(invalid.Warnings, warning => warning.Contains("capturePinHotkey", StringComparison.Ordinal));
        Assert.Equal(2, invalid.Warnings.Count);
    }

    [Fact]
    public void Serialize_AndParse_V18Fields_RoundTrip()
    {
        var settings = new AppSettings
        {
            SaveFormat = SaveFormat.Webp,
            ImageQuality = ImageQuality.High,
            CaptureSaveHotkey = "ctrl+shift+s",
            CapturePinHotkey = string.Empty,
            CaptureOcrHotkey = "Ctrl+Alt+O",
        };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"saveFormat\": \"webp\"", json);
        Assert.Contains("\"imageQuality\": \"high\"", json);
        Assert.Contains("\"captureSaveHotkey\": \"Ctrl+Shift+S\"", json);
        Assert.Contains("\"capturePinHotkey\": \"\"", json);
        Assert.Contains("\"captureOcrHotkey\": \"Ctrl+Alt+O\"", json);

        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(SaveFormat.Webp, parsed.Settings.SaveFormat);
        Assert.Equal(ImageQuality.High, parsed.Settings.ImageQuality);
        Assert.Equal("Ctrl+Shift+S", parsed.Settings.CaptureSaveHotkey);
        Assert.Equal(string.Empty, parsed.Settings.CapturePinHotkey);
        Assert.Equal("Ctrl+Alt+O", parsed.Settings.CaptureOcrHotkey);

        // 非法枚举值序列化时规范化回默认。
        string normalized = SettingsCodec.Serialize(new AppSettings
        {
            SaveFormat = (SaveFormat)99,
            ImageQuality = (ImageQuality)99,
            CaptureSaveHotkey = "not-a-hotkey",
            CapturePinHotkey = null!,
            CaptureOcrHotkey = "   ",
        });
        SettingsParseResult fallback = SettingsCodec.Parse(normalized);
        Assert.Empty(fallback.Warnings);
        Assert.Equal(SaveFormat.Png, fallback.Settings.SaveFormat);
        Assert.Equal(ImageQuality.Medium, fallback.Settings.ImageQuality);
        Assert.Equal("Ctrl+Alt+S", fallback.Settings.CaptureSaveHotkey);
        Assert.Equal(string.Empty, fallback.Settings.CapturePinHotkey);
        Assert.Equal(string.Empty, fallback.Settings.CaptureOcrHotkey);
    }

    [Fact]
    public void Parse_FieldNames_AreCaseInsensitive()
    {
        SettingsParseResult result = SettingsCodec.Parse("""
        { "SAVEFORMAT": "jpg", "ImageQuality": "LOW", "CAPTURESAVEHOTKEY": "Ctrl+Shift+S" }
        """);
        Assert.Empty(result.Warnings);
        Assert.Equal(SaveFormat.Jpg, result.Settings.SaveFormat);
        Assert.Equal(ImageQuality.Low, result.Settings.ImageQuality);
        Assert.Equal("Ctrl+Shift+S", result.Settings.CaptureSaveHotkey);
    }
}

public class V18FileNameTemplateTests
{
    private static readonly DateTime Sample = new(2026, 12, 29, 1, 2, 3);

    [Fact]
    public void NewPlaceholders_SubstituteDimensionsWindowAndApp()
    {
        string name = CaptureNaming.FormatFileName(
            Sample,
            CaptureFileType.Screenshot,
            "{type}_{w}x{h}_{window}_{app}_{seq}",
            7,
            SaveFormat.Png,
            2560,
            1440,
            "无标题 - 记事本",
            "notepad");
        Assert.Equal("截图_2560x1440_无标题 - 记事本_notepad_7.png", name);

        string longName = CaptureNaming.FormatFileName(
            Sample,
            CaptureFileType.LongScreenshot,
            "{type}_{w}x{h}_{window}_{app}",
            1,
            SaveFormat.Jpg,
            1080,
            4096,
            "文档.pdf",
            "AcroRd32");
        Assert.Equal("长截图_1080x4096_文档.pdf_AcroRd32.jpg", longName);

        string pinName = CaptureNaming.FormatFileName(
            Sample,
            CaptureFileType.Pin,
            "{type}_{w}x{h}_{window}_{app}",
            2,
            SaveFormat.Webp,
            800,
            600,
            null,
            null);
        Assert.Equal("贴图_800x600__.webp", pinName);
    }

    [Fact]
    public void NewPlaceholders_AreAcceptedByTemplateValidation()
    {
        Assert.True(CaptureNaming.TryNormalizeFileNameTemplate("{type}_{w}_{h}_{window}_{app}", out string normalized, out string? error));
        Assert.Null(error);
        Assert.Equal("{type}_{w}_{h}_{window}_{app}", normalized);

        Assert.True(CaptureNaming.TryNormalizeFileNameTemplate("{w}x{h}_{window}_{app}_{yyyyMMdd}", out _, out _));
        Assert.False(CaptureNaming.TryNormalizeFileNameTemplate("{width}_{height}", out _, out string? unknownError));
        Assert.Contains("未知占位符", unknownError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a\\b/c:d*e?f\"g<h>i|j", "a_b_c_d_e_f_g_h_i_j")]
    [InlineData("  hello world  ", "hello world")]
    [InlineData("line1\nline2\tline3", "line1_line2_line3")]
    [InlineData("ctrl\u0001char\u007f", "ctrl_char_")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void PlaceholderValues_SanitizeIllegalAndControlChars_AndTrim(string raw, string expected)
    {
        Assert.Equal(expected, CaptureNaming.SanitizePlaceholderValue(raw));
        Assert.Equal(string.Empty, CaptureNaming.SanitizePlaceholderValue(null));
    }

    [Fact]
    public void PlaceholderValues_TruncateTo64Chars()
    {
        string longTitle = new('标', 100);
        string sanitized = CaptureNaming.SanitizePlaceholderValue(longTitle);
        Assert.Equal(64, sanitized.Length);
        Assert.Equal(new string('标', 64), sanitized);

        string withSpaceAtBoundary = new string('a', 63) + " bbb";
        string truncated = CaptureNaming.SanitizePlaceholderValue(withSpaceAtBoundary);
        Assert.Equal(63, truncated.Length);
        Assert.Equal(new string('a', 63), truncated);

        string mixed = new string('a', 30) + "/" + new string('b', 60);
        string mixedSanitized = CaptureNaming.SanitizePlaceholderValue(mixed);
        Assert.Equal(64, mixedSanitized.Length);
        Assert.Equal(new string('a', 30) + "_" + new string('b', 33), mixedSanitized);
    }

    [Fact]
    public void WindowAndApp_EmptyWhenMissing_AndTrimmedInFilename()
    {
        Assert.Equal("截图_.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{window}", 1, SaveFormat.Png, 100, 100, null, null));
        Assert.Equal("截图__.jpg", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{window}{app}", 1, SaveFormat.Jpg, 100, 100, "   ", "\t"));
        Assert.Equal("截图.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{window}{app}", 1, SaveFormat.Png, 100, 100, null, null));

        string name = CaptureNaming.FormatFileName(
            Sample,
            CaptureFileType.Screenshot,
            "{type}_{window}_{app}",
            1,
            SaveFormat.Png,
            100,
            100,
            " C:\\Temp/a:b*c?d\"e<f>g|h ",
            "my app.exe");
        Assert.Equal("截图_C__Temp_a_b_c_d_e_f_g_h_my app.exe.png", name);
    }

    [Fact]
    public void FormatExtension_FollowsSelectedFormat_AndReplacesTemplateImageExtension()
    {
        Assert.Equal("截图_20261229_010203.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, null, 1, SaveFormat.Png, 100, 100));
        Assert.Equal("截图_20261229_010203.jpg", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, null, 1, SaveFormat.Jpg, 100, 100));
        Assert.Equal("截图_20261229_010203.webp", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, null, 1, SaveFormat.Webp, 100, 100));

        Assert.Equal("截图_5.jpg", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{seq}.png", 5, SaveFormat.Jpg, 10, 10));
        Assert.Equal("截图_5.webp", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{seq}.jpg", 5, SaveFormat.Webp, 10, 10));
        Assert.Equal("截图_5.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{seq}.webp", 5, SaveFormat.Png, 10, 10));
        Assert.Equal("截图_5.jpg", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{seq}.jpeg", 5, SaveFormat.Jpg, 10, 10));
        Assert.Equal("截图_5.keep.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{seq}.keep", 5, SaveFormat.Png, 10, 10));
    }

    [Fact]
    public void InvalidTemplate_StillFallsBackToDefault_WithSelectedFormatExtension()
    {
        string name = CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{unknown}", 3, SaveFormat.Webp, 100, 100, "w", "a");
        Assert.Equal("截图_20261229_010203.webp", name);
        Assert.Equal("贴图_20261229_010203.jpg", CaptureNaming.FormatFileName(Sample, CaptureFileType.Pin, "a/b", 3, SaveFormat.Jpg, 100, 100));
    }

    [Fact]
    public void ZeroDimensions_RenderEmpty()
    {
        Assert.Equal("截图_x.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{type}_{w}x{h}", 1, SaveFormat.Png, 0, 0));
        Assert.Equal("1920x1080.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "{w}x{h}", 1, SaveFormat.Png, 1920, 1080));
    }

    [Fact]
    public void RuntimeLongRenderedBaseName_IsClampedTo160Chars()
    {
        string template = new string('a', 110) + "{window}";
        Assert.True(CaptureNaming.TryNormalizeFileNameTemplate(template, out string normalized, out string? error));
        Assert.Null(error);
        string name = CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, normalized, 1, SaveFormat.Png, 100, 100, new string('窗', 64), "app");
        string baseName = name[..^4];
        Assert.Equal(CaptureNaming.MaxRenderedBaseNameLength, baseName.Length);
        Assert.Equal(new string('a', 110) + new string('窗', 50), baseName);
        Assert.EndsWith(".png", name);
    }

    [Fact]
    public void EnsureExtension_FollowsFormatAndKeepsExistingMatchingExtension()
    {
        Assert.Equal("a.png", CaptureNaming.EnsureExtension("a", SaveFormat.Png));
        Assert.Equal("a.PNG", CaptureNaming.EnsureExtension("a.PNG", SaveFormat.Png));
        Assert.Equal("a.jpg", CaptureNaming.EnsureExtension("a", SaveFormat.Jpg));
        Assert.Equal("a.JPG", CaptureNaming.EnsureExtension("a.JPG", SaveFormat.Jpg));
        Assert.Equal("a.webp", CaptureNaming.EnsureExtension("a", SaveFormat.Webp));
        Assert.Equal("a.png.jpg", CaptureNaming.EnsureExtension("a.png", SaveFormat.Jpg));
        Assert.Equal("a.jpg.webp", CaptureNaming.EnsureExtension("a.jpg", SaveFormat.Webp));
        Assert.Equal("a.png", CaptureNaming.EnsurePngExtension("a"));
    }

    [Theory]
    [InlineData(SaveFormat.Png, "shot.png")]
    [InlineData(SaveFormat.Jpg, "shot.jpg")]
    [InlineData(SaveFormat.Webp, "shot.webp")]
    public void ResolveUniquePath_PreservesSelectedFormatExtension_AndAppendsSuffixBeforeExtension(SaveFormat format, string expectedFirst)
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v18-naming");
        string fileName = CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, "shot", 1, format, 100, 100);
        Assert.Equal(expectedFirst, fileName);
        string first = AutoActionPolicy.ResolveUniquePath(dir, fileName, _ => false);
        Assert.Equal(Path.Combine(dir, expectedFirst), first);

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { first };
        string second = AutoActionPolicy.ResolveUniquePath(dir, fileName, existing.Contains);
        string ext = SaveFormats.GetExtension(format);
        Assert.Equal(Path.Combine(dir, $"shot_2{ext}"), second);
        existing.Add(second);
        string third = AutoActionPolicy.ResolveUniquePath(dir, fileName, existing.Contains);
        Assert.Equal(Path.Combine(dir, $"shot_3{ext}"), third);
    }

    [Fact]
    public void FormatFileNameWithNextSequence_NewOverload_UsesFormatDimensionsAndNextSequence()
    {
        int peek = CaptureNaming.PeekSequence();
        string name = CaptureNaming.FormatFileNameWithNextSequence(
            Sample,
            CaptureFileType.Screenshot,
            "{type}_{seq}_{w}x{h}_{app}",
            SaveFormat.Webp,
            640,
            480,
            null,
            "demo");
        Assert.Equal($"截图_{peek}_640x480_demo.webp", name);
        Assert.Equal(peek + 1, CaptureNaming.PeekSequence());
    }
}

public class V18HotkeySetRulesTests
{
    private static HotkeyGesture G(string text)
    {
        Assert.True(HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out string? error), error);
        return gesture;
    }

    [Fact]
    public void FindConflict_SixHotkeys_AllPairsDetected()
    {
        HotkeyGesture p = G("Alt+A");
        HotkeyGesture fs = G("Ctrl+Alt+A");
        HotkeyGesture fx = G("Ctrl+Alt+F");
        HotkeyGesture qs = G("Ctrl+Alt+S");
        HotkeyGesture qp = G("Ctrl+Alt+P");
        HotkeyGesture qo = G("Ctrl+Alt+O");

        Assert.Null(HotkeySetRules.FindConflict(p, fs, fx, qs, qp, qo));
        Assert.Null(HotkeySetRules.FindConflict(p, null, null, null, null, null));
        Assert.Null(HotkeySetRules.FindConflict(p, fs, null, qs, null, qo));

        HotkeyGesture?[] values = { p, fs, fx, qs, qp, qo };
        HotkeySlot[] slots =
        {
            HotkeySlot.Primary,
            HotkeySlot.Fullscreen,
            HotkeySlot.FixedRegion,
            HotkeySlot.QuickSave,
            HotkeySlot.QuickPin,
            HotkeySlot.QuickOcr,
        };
        for (int i = 0; i < values.Length; i++)
        {
            for (int j = i + 1; j < values.Length; j++)
            {
                HotkeyGesture?[] copy = (HotkeyGesture?[])values.Clone();
                copy[j] = copy[i];
                HotkeyConflict? conflict = HotkeySetRules.FindConflictDetails(copy[0]!.Value, copy[1], copy[2], copy[3], copy[4], copy[5]);
                Assert.NotNull(conflict);
                Assert.Equal(slots[i], conflict!.First);
                Assert.Equal(slots[j], conflict.Second);
                Assert.Equal(copy[i], conflict.Gesture);
                Assert.Contains(HotkeySetRules.GetSlotDisplayName(slots[j]), conflict.Message, StringComparison.Ordinal);
                Assert.Contains(HotkeySetRules.GetSlotDisplayName(slots[i]), conflict.Message, StringComparison.Ordinal);
                Assert.Contains("不能与", conflict.Message, StringComparison.Ordinal);
                Assert.EndsWith("。", conflict.Message, StringComparison.Ordinal);
                Assert.Equal(conflict.Message, HotkeySetRules.FindConflict(copy[0]!.Value, copy[1], copy[2], copy[3], copy[4], copy[5]));
            }
        }
    }

    [Fact]
    public void FindConflict_ExistingThreeHotkeyMessages_Unchanged()
    {
        HotkeyGesture primary = G("Alt+A");
        HotkeyGesture a = G("Ctrl+Alt+A");
        HotkeyGesture f = G("Ctrl+Alt+F");
        Assert.Null(HotkeySetRules.FindConflict(primary, a, f));
        Assert.Equal("全屏截图热键不能与截图热键相同（Alt+A）。", HotkeySetRules.FindConflict(primary, primary, f));
        Assert.Equal("固定区域截图热键不能与全屏截图热键相同（Ctrl+Alt+A）。", HotkeySetRules.FindConflict(primary, a, a));
    }

    [Fact]
    public void FindConflictForSlot_IdentifiesConflictingOtherSlot()
    {
        HotkeyGesture p = G("Alt+A");
        HotkeyGesture fs = G("Ctrl+Alt+A");
        HotkeyGesture qp = G("Ctrl+Alt+P");

        Assert.Null(HotkeySetRules.FindConflictForSlot(HotkeySlot.QuickPin, p, fs, null, null, qp, null));

        HotkeyConflict? conflict = HotkeySetRules.FindConflictForSlot(HotkeySlot.QuickPin, p, fs, null, null, fs, null);
        Assert.NotNull(conflict);
        Assert.Equal(HotkeySlot.Fullscreen, conflict!.First);
        Assert.Equal(HotkeySlot.QuickPin, conflict.Second);
        Assert.Equal("截图并贴图热键不能与全屏截图热键相同（Ctrl+Alt+A）。", conflict.Message);

        HotkeyConflict? reversed = HotkeySetRules.FindConflictForSlot(HotkeySlot.Fullscreen, p, fs, null, null, fs, null);
        Assert.NotNull(reversed);
        Assert.Equal(HotkeySlot.Fullscreen, reversed!.First);
        Assert.Equal(HotkeySlot.QuickPin, reversed.Second);
        Assert.Equal(conflict.Message, reversed.Message);

        HotkeyConflict? withLater = HotkeySetRules.FindConflictForSlot(HotkeySlot.QuickSave, p, fs, null, qp, qp, null);
        Assert.NotNull(withLater);
        Assert.Equal(HotkeySlot.QuickSave, withLater!.First);
        Assert.Equal(HotkeySlot.QuickPin, withLater.Second);
        Assert.Contains("截图并贴图热键不能与截图并保存热键相同", withLater.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildTransition_SixHotkeys_OrdersUnregisterRegisterAndRollback()
    {
        HotkeyGesture p = G("Alt+A");
        HotkeyGesture fs = G("Ctrl+Alt+A");
        HotkeyGesture fx = G("Ctrl+Alt+F");
        HotkeyGesture fxNew = G("Ctrl+Alt+G");
        HotkeyGesture qs = G("Ctrl+Alt+S");
        HotkeyGesture qp = G("Ctrl+Alt+P");
        HotkeyGesture qo = G("Ctrl+Alt+O");

        HotkeySetTransition transition = HotkeySetRules.BuildTransition(
            p, true,
            fs, true,
            fx, false,
            qs, true,
            qp, true,
            null, false,
            p, fs, fxNew, qs, null, qo);
        Assert.True(transition.AnyValueChanged);
        Assert.Equal(
            new[] { HotkeySlot.Primary, HotkeySlot.Fullscreen, HotkeySlot.QuickSave, HotkeySlot.QuickPin },
            transition.UnregisterOrder.ToArray());
        Assert.Equal(
            new[]
            {
                new HotkeyRegistrationTarget(HotkeySlot.Primary, p),
                new HotkeyRegistrationTarget(HotkeySlot.Fullscreen, fs),
                new HotkeyRegistrationTarget(HotkeySlot.FixedRegion, fxNew),
                new HotkeyRegistrationTarget(HotkeySlot.QuickSave, qs),
                new HotkeyRegistrationTarget(HotkeySlot.QuickOcr, qo),
            },
            transition.RegisterOrder.ToArray());
        Assert.Equal(
            new[]
            {
                new HotkeyRegistrationTarget(HotkeySlot.Primary, p),
                new HotkeyRegistrationTarget(HotkeySlot.Fullscreen, fs),
                new HotkeyRegistrationTarget(HotkeySlot.QuickSave, qs),
                new HotkeyRegistrationTarget(HotkeySlot.QuickPin, qp),
            },
            transition.RollbackRegisterOrder.ToArray());
    }

    [Fact]
    public void BuildTransition_SixHotkeys_NoValueChangeReturnsEmptyPlan()
    {
        HotkeyGesture p = G("Alt+A");
        HotkeyGesture qs = G("Ctrl+Alt+S");
        HotkeySetTransition same = HotkeySetRules.BuildTransition(
            p, true,
            null, false,
            null, false,
            qs, true,
            null, false,
            null, false,
            p, null, null, qs, null, null);
        Assert.False(same.AnyValueChanged);
        Assert.Empty(same.UnregisterOrder);
        Assert.Empty(same.RegisterOrder);
        Assert.Empty(same.RollbackRegisterOrder);
    }

    [Fact]
    public void BuildTransition_ThreeHotkeyOverload_RemainsCompatibleWithV16Rules()
    {
        HotkeyGesture pOld = G("Alt+A");
        HotkeyGesture fOld = G("Ctrl+Alt+A");
        HotkeyGesture xOld = G("Ctrl+Alt+F");
        HotkeyGesture xNew = G("Ctrl+Alt+G");
        HotkeySetTransition changed = HotkeySetRules.BuildTransition(pOld, true, fOld, true, xOld, true, pOld, fOld, xNew);
        Assert.True(changed.AnyValueChanged);
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Fullscreen, HotkeySlot.FixedRegion }, changed.UnregisterOrder.ToArray());
        Assert.Equal(3, changed.RegisterOrder.Count);
        Assert.Equal(3, changed.RollbackRegisterOrder.Count);
        Assert.All(changed.RegisterOrder, target => Assert.NotEqual(HotkeySlot.QuickSave, target.Slot));
    }
}

[Collection("WpfSta")]
public class V18ImageEncodingTests
{
    private readonly WpfStaFixture _wpf;

    public V18ImageEncodingTests(WpfStaFixture wpf)
    {
        _wpf = wpf;
    }

    private static BitmapSource CreateNoiseBitmap(int width, int height)
    {
        byte[] pixels = new byte[width * height * 4];
        uint state = 0x12345678u;
        for (int i = 0; i < pixels.Length; i += 4)
        {
            state = state * 1664525u + 1013904223u;
            byte r = (byte)(state >> 24);
            state = state * 1664525u + 1013904223u;
            byte g = (byte)(state >> 24);
            state = state * 1664525u + 1013904223u;
            byte b = (byte)(state >> 24);
            pixels[i] = b;
            pixels[i + 1] = g;
            pixels[i + 2] = r;
            pixels[i + 3] = 255;
        }

        BitmapSource bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bitmap.Freeze();
        return bitmap;
    }

    private static BitmapSource CreateTransparentStatusBitmap(int width, int height, out int opaqueX, out int opaqueY)
    {
        byte[] pixels = new byte[width * height * 4];
        opaqueX = width / 2;
        opaqueY = height / 2;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int offset = ((y * width) + x) * 4;
                bool opaque = x >= opaqueX - 3 && x <= opaqueX + 3 && y >= opaqueY - 3 && y <= opaqueY + 3;
                pixels[offset] = 0;        // B
                pixels[offset + 1] = 0;    // G
                pixels[offset + 2] = 255;  // R（红色）
                pixels[offset + 3] = opaque ? (byte)255 : (byte)0;
            }
        }

        BitmapSource bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bitmap.Freeze();
        return bitmap;
    }

    [Fact]
    public void Encoders_ProduceExpectedHeaders_AndDecodableDimensions()
    {
        (byte[] png, byte[] jpg, byte[] webp) = _wpf.Run(() =>
        {
            BitmapSource image = CreateNoiseBitmap(160, 100);
            return (
                ImageWriter.EncodeToBytes(image, SaveFormat.Png, ImageQuality.Medium),
                ImageWriter.EncodeToBytes(image, SaveFormat.Jpg, ImageQuality.Medium),
                ImageWriter.EncodeToBytes(image, SaveFormat.Webp, ImageQuality.Medium));
        });

        // PNG 文件头 89 50 4E 47 0D 0A 1A 0A
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png.Take(8).ToArray());
        // JPEG SOI + marker
        Assert.Equal(0xFF, jpg[0]);
        Assert.Equal(0xD8, jpg[1]);
        Assert.Equal(0xFF, jpg[2]);
        // WebP RIFF....WEBP
        Assert.Equal("RIFF", Encoding.ASCII.GetString(webp, 0, 4));
        Assert.Equal("WEBP", Encoding.ASCII.GetString(webp, 8, 4));

        using SixLabors.ImageSharp.Image pngImage = SixLabors.ImageSharp.Image.Load(png);
        Assert.Equal(160, pngImage.Width);
        Assert.Equal(100, pngImage.Height);
        using SixLabors.ImageSharp.Image jpgImage = SixLabors.ImageSharp.Image.Load(jpg);
        Assert.Equal(160, jpgImage.Width);
        Assert.Equal(100, jpgImage.Height);
        using SixLabors.ImageSharp.Image webpImage = SixLabors.ImageSharp.Image.Load(webp);
        Assert.Equal(160, webpImage.Width);
        Assert.Equal(100, webpImage.Height);
    }

    [Fact]
    public void QualityLevels_ProduceIncreasingFileSizes_ForJpgAndWebp()
    {
        (byte[] jpgLow, byte[] jpgMedium, byte[] jpgHigh, byte[] webpLow, byte[] webpMedium, byte[] webpHigh, byte[] pngLow, byte[] pngHigh) = _wpf.Run(() =>
        {
            BitmapSource image = CreateNoiseBitmap(256, 192);
            return (
                ImageWriter.EncodeToBytes(image, SaveFormat.Jpg, ImageQuality.Low),
                ImageWriter.EncodeToBytes(image, SaveFormat.Jpg, ImageQuality.Medium),
                ImageWriter.EncodeToBytes(image, SaveFormat.Jpg, ImageQuality.High),
                ImageWriter.EncodeToBytes(image, SaveFormat.Webp, ImageQuality.Low),
                ImageWriter.EncodeToBytes(image, SaveFormat.Webp, ImageQuality.Medium),
                ImageWriter.EncodeToBytes(image, SaveFormat.Webp, ImageQuality.High),
                ImageWriter.EncodeToBytes(image, SaveFormat.Png, ImageQuality.Low),
                ImageWriter.EncodeToBytes(image, SaveFormat.Png, ImageQuality.High));
        });

        Assert.True(jpgLow.Length < jpgMedium.Length, $"JPG low={jpgLow.Length} medium={jpgMedium.Length}");
        Assert.True(jpgMedium.Length < jpgHigh.Length, $"JPG medium={jpgMedium.Length} high={jpgHigh.Length}");
        Assert.True(webpLow.Length < webpMedium.Length, $"WebP low={webpLow.Length} medium={webpMedium.Length}");
        Assert.True(webpMedium.Length < webpHigh.Length, $"WebP medium={webpMedium.Length} high={webpHigh.Length}");
        // PNG 无损，质量档位不影响文件大小。
        Assert.Equal(pngLow.Length, pngHigh.Length);
        Assert.True(jpgHigh.Length > jpgLow.Length);
        Assert.True(webpHigh.Length > webpLow.Length);
    }

    [Fact]
    public void TransparentImage_JpgCompositesOnWhite_PngAndWebpPreserveAlpha()
    {
        (byte[] png, byte[] jpg, byte[] webp, int opaqueX, int opaqueY) = _wpf.Run(() =>
        {
            BitmapSource image = CreateTransparentStatusBitmap(32, 32, out int ox, out int oy);
            return (
                ImageWriter.EncodeToBytes(image, SaveFormat.Png, ImageQuality.Medium),
                ImageWriter.EncodeToBytes(image, SaveFormat.Jpg, ImageQuality.High),
                ImageWriter.EncodeToBytes(image, SaveFormat.Webp, ImageQuality.High),
                ox,
                oy);
        });

        // PNG：透明角 alpha=0，中心不透明红色。
        using (SixLabors.ImageSharp.Image<Rgba32> pngImage = SixLabors.ImageSharp.Image.Load<Rgba32>(png))
        {
            Rgba32 corner = pngImage[0, 0];
            Assert.Equal(0, corner.A);
            Rgba32 center = pngImage[opaqueX, opaqueY];
            Assert.Equal(255, center.A);
            Assert.True(center.R > 200 && center.G < 60 && center.B < 60, $"PNG center={center}");
        }

        // WebP：保留 alpha，中心不透明红色。
        using (SixLabors.ImageSharp.Image<Rgba32> webpImage = SixLabors.ImageSharp.Image.Load<Rgba32>(webp))
        {
            Rgba32 corner = webpImage[0, 0];
            Assert.Equal(0, corner.A);
            Rgba32 center = webpImage[opaqueX, opaqueY];
            Assert.Equal(255, center.A);
            Assert.True(center.R > 200 && center.G < 70 && center.B < 70, $"WebP center={center}");
        }

        // JPG：透明区域合成到白色背景，中心仍为红色。
        using (SixLabors.ImageSharp.Image<Rgba32> jpgImage = SixLabors.ImageSharp.Image.Load<Rgba32>(jpg))
        {
            Rgba32 corner = jpgImage[0, 0];
            Assert.True(corner.R > 240 && corner.G > 240 && corner.B > 240, $"JPG corner={corner}");
            Assert.Equal(255, corner.A);
            Rgba32 center = jpgImage[opaqueX, opaqueY];
            Assert.True(center.R > 200 && center.G < 80 && center.B < 80, $"JPG center={center}");
        }
    }

    [Fact]
    public void FlattenToWhite_CompositesStraightAndPremultipliedAlphaExactly()
    {
        (byte[] straight, byte[] premultiplied) = _wpf.Run(() =>
        {
            // 2x1 Bgra32（直通 alpha）：透明 (B=10,G=20,R=30,A=0) + 半透明红 (B=0,G=0,R=255,A=128)
            byte[] straightPixels =
            {
                10, 20, 30, 0,
                0, 0, 255, 128,
            };
            BitmapSource straightSource = BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, null, straightPixels, 8);
            BitmapSource straightFlat = ImageWriter.FlattenToWhite(straightSource);
            byte[] straightOut = new byte[8];
            straightFlat.CopyPixels(straightOut, 8, 0);

            // 2x1 Pbgra32（预乘 alpha）：全透明 + 半透明红预乘 (B=0,G=0,R=128,A=128)
            byte[] premulPixels =
            {
                0, 0, 0, 0,
                0, 0, 128, 128,
            };
            BitmapSource premulSource = BitmapSource.Create(2, 1, 96, 96, PixelFormats.Pbgra32, null, premulPixels, 8);
            BitmapSource premulFlat = ImageWriter.FlattenToWhite(premulSource);
            byte[] premulOut = new byte[8];
            premulFlat.CopyPixels(premulOut, 8, 0);
            return (straightOut, premulOut);
        });

        // 透明 → 纯白
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, straight.Take(4).ToArray());
        // 半透明红 → (R=255,G=127,B=127,A=255)
        Assert.Equal(new byte[] { 127, 127, 255, 255 }, straight.Skip(4).Take(4).ToArray());
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, premultiplied.Take(4).ToArray());
        Assert.Equal(new byte[] { 127, 127, 255, 255 }, premultiplied.Skip(4).Take(4).ToArray());
    }

    [Fact]
    public void Save_WritesSelectedFormatToDisk_CreatingDirectories()
    {
        string root = Path.Combine(Path.GetTempPath(), "xhai-v18-tests", Guid.NewGuid().ToString("N"));
        string path = Path.Combine(root, "nested", "shot.webp");
        try
        {
            (byte[] saved, byte[] inMemory) = _wpf.Run(() =>
            {
                BitmapSource image = CreateNoiseBitmap(48, 32);
                ImageWriter.Save(image, path, SaveFormat.Webp, ImageQuality.High);
                return (File.ReadAllBytes(path), ImageWriter.EncodeToBytes(image, SaveFormat.Webp, ImageQuality.High));
            });
            Assert.True(File.Exists(path));
            Assert.Equal("RIFF", Encoding.ASCII.GetString(saved, 0, 4));
            Assert.Equal("WEBP", Encoding.ASCII.GetString(saved, 8, 4));
            Assert.Equal(inMemory.Length, saved.Length);
            using SixLabors.ImageSharp.Image decoded = SixLabors.ImageSharp.Image.Load(saved);
            Assert.Equal(48, decoded.Width);
            Assert.Equal(32, decoded.Height);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public void PngWriter_StillWritesPng_ForClipboardAndHistory()
    {
        (byte[] png, byte[] lowJpg) = _wpf.Run(() =>
        {
            BitmapSource image = CreateNoiseBitmap(24, 16);
            return (PngWriter.EncodeToBytes(image), ImageWriter.EncodeToBytes(image, SaveFormat.Jpg, ImageQuality.Low));
        });
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png.Take(8).ToArray());
        Assert.Equal(0xFF, lowJpg[0]);
        Assert.Equal(0xD8, lowJpg[1]);
    }
}
