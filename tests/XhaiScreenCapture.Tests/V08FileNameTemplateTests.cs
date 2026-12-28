using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

public class V08FileNameTemplateTests
{
    private static readonly DateTime Sample = new(2026, 12, 29, 1, 2, 3);

    [Fact]
    public void DefaultTemplate_FormatsAllThreeTypes_WithTimestampAndPngExtension()
    {
        Assert.Equal("{type}_{yyyyMMdd}_{HHmmss}", CaptureNaming.DefaultFileNameTemplate);
        Assert.Equal("截图_20261229_010203.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, null, 1));
        Assert.Equal("长截图_20261229_010203.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.LongScreenshot, null, 1));
        Assert.Equal("贴图_20261229_010203.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Pin, null, 1));
        Assert.Equal("截图_20261229_010203.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, CaptureNaming.DefaultFileNameTemplate, 9));
        Assert.Equal(CaptureNaming.FormatPngFileName(Sample), CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, null, 1));
        Assert.Equal(CaptureNaming.FormatLongPngFileName(Sample), CaptureNaming.FormatFileName(Sample, CaptureFileType.LongScreenshot, null, 1));
        Assert.Equal(CaptureNaming.FormatPinPngFileName(Sample), CaptureNaming.FormatFileName(Sample, CaptureFileType.Pin, null, 1));
    }

    [Theory]
    [InlineData("{type}-{yyyy}-{MM}-{dd}_{HH}.{mm}.{ss}", "截图-2026-12-29_01.02.03.png")]
    [InlineData("{yyyyMMdd}-{HHmmss}_{type}", "20261229-010203_截图.png")]
    [InlineData("{type}_{seq}", "截图_7.png")]
    [InlineData("我的图_{type}_{yyyy}{MM}{dd}_{seq}", "我的图_截图_20261229_7.png")]
    [InlineData("{type}_{yyyy}_{MM}_{dd}_{HH}_{mm}_{ss}_{seq}", "截图_2026_12_29_01_02_03_7.png")]
    public void CustomTemplates_SubstituteAllPlaceholders(string template, string expected)
    {
        CaptureNaming.TryNormalizeFileNameTemplate(template, out string normalized, out string? error);
        Assert.Null(error);
        Assert.Equal(expected, CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, normalized, 7));

        Assert.Equal(expected.Replace("截图", "长截图"), CaptureNaming.FormatFileName(Sample, CaptureFileType.LongScreenshot, normalized, 7));
        Assert.Equal(expected.Replace("截图", "贴图"), CaptureNaming.FormatFileName(Sample, CaptureFileType.Pin, normalized, 7));
    }

    [Fact]
    public void TemplateWithPngSuffix_DoesNotDuplicateExtension_AndNormalizesWhitespace()
    {
        Assert.True(CaptureNaming.TryNormalizeFileNameTemplate("  {type}_{seq}.png  ", out string normalized, out string? error));
        Assert.Null(error);
        Assert.Equal("{type}_{seq}.png", normalized);
        Assert.Equal("截图_5.png", CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, normalized, 5));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("...")]
    [InlineData(" . . ")]
    [InlineData("a\\b")]
    [InlineData("a/b")]
    [InlineData("a:b")]
    [InlineData("a*b")]
    [InlineData("a?b")]
    [InlineData("a\"b")]
    [InlineData("a<b")]
    [InlineData("a>b")]
    [InlineData("a|b")]
    [InlineData("{unknown}")]
    [InlineData("{type")]
    [InlineData("type}")]
    [InlineData("{}")]
    [InlineData("{type}.")]
    [InlineData("{type} .")]
    [InlineData("abc\u0001def")]
    public void InvalidTemplates_AreRejected_WithError_AndFormatFallsBackToDefault(string? template)
    {
        Assert.False(CaptureNaming.TryNormalizeFileNameTemplate(template, out string normalized, out string? error));
        Assert.Equal(string.Empty, normalized);
        Assert.False(string.IsNullOrWhiteSpace(error));

        string fileName = CaptureNaming.FormatFileName(Sample, CaptureFileType.Screenshot, template, 3);
        Assert.Equal("截图_20261229_010203.png", fileName);
    }

    [Fact]
    public void TooLongTemplate_IsRejected_AndLongRenderedNameIsRejected()
    {
        string tooLongTemplate = new('a', CaptureNaming.MaxFileNameTemplateLength + 1);
        Assert.False(CaptureNaming.TryNormalizeFileNameTemplate(tooLongTemplate, out _, out string? error));
        Assert.Contains("过长", error, StringComparison.Ordinal);

        string maxTemplate = new('a', CaptureNaming.MaxFileNameTemplateLength);
        Assert.True(CaptureNaming.TryNormalizeFileNameTemplate(maxTemplate, out _, out _));

        // 模板本身 120 字符合法；通过复合占位符/长字面量渲染后基础名超过 160 则拒绝。
        string longRenderedTemplate = new string('b', 150) + "{yyyyMMdd}";
        Assert.False(CaptureNaming.TryNormalizeFileNameTemplate(longRenderedTemplate, out _, out string? renderedError));
        Assert.Contains("过长", renderedError, StringComparison.Ordinal);
    }

    [Fact]
    public void Sequence_PeekDoesNotConsume_NextConsumesAndIncrements()
    {
        int peek = CaptureNaming.PeekSequence();
        int next = CaptureNaming.NextSequence();
        Assert.Equal(peek, next);
        Assert.Equal(peek + 1, CaptureNaming.PeekSequence());

        string fileName = CaptureNaming.FormatFileNameWithNextSequence(Sample, CaptureFileType.Pin, "{type}_{seq}");
        Assert.Equal($"贴图_{peek + 1}.png", fileName);
        Assert.Equal(peek + 2, CaptureNaming.PeekSequence());
    }

    [Fact]
    public void SettingsCodec_MissingFileNameTemplate_UsesDefaultWithoutWarning()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "hotkey": "Alt+A", "uiFont": "等线" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(CaptureNaming.DefaultFileNameTemplate, result.Settings.FileNameTemplate);
        Assert.Equal(AppSettings.DefaultFileNameTemplate, result.Settings.FileNameTemplate);
    }

    [Fact]
    public void SettingsCodec_CustomTemplate_RoundTripsAndNormalizes()
    {
        var settings = new AppSettings { FileNameTemplate = "  {type}-{yyyyMMdd}-{HHmmss}-{seq}  " };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"fileNameTemplate\": \"{type}-{yyyyMMdd}-{HHmmss}-{seq}\"", json);

        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal("{type}-{yyyyMMdd}-{HHmmss}-{seq}", parsed.Settings.FileNameTemplate);
    }

    [Theory]
    [InlineData("""{ "fileNameTemplate": "" }""")]
    [InlineData("""{ "fileNameTemplate": "   " }""")]
    [InlineData("""{ "fileNameTemplate": "a/b" }""")]
    [InlineData("""{ "fileNameTemplate": "a:b" }""")]
    [InlineData("""{ "fileNameTemplate": "a*b" }""")]
    [InlineData("""{ "fileNameTemplate": "..." }""")]
    [InlineData("""{ "fileNameTemplate": "{unknown}" }""")]
    [InlineData("""{ "fileNameTemplate": 123 }""")]
    [InlineData("""{ "fileNameTemplate": null }""")]
    public void SettingsCodec_InvalidTemplate_FallsBackToDefaultWithWarning_AndKeepsOtherFields(string templateJson)
    {
        string json = templateJson.Insert(1, " \"uiFont\": \"楷体\", \"snapThresholdPx\": 12,");
        SettingsParseResult result = SettingsCodec.Parse(json);
        Assert.Equal(CaptureNaming.DefaultFileNameTemplate, result.Settings.FileNameTemplate);
        Assert.Equal("楷体", result.Settings.UiFont);
        Assert.Equal(12, result.Settings.SnapThresholdPx);
        Assert.Contains(result.Warnings, w => w.Contains("fileNameTemplate", StringComparison.Ordinal));
        Assert.Contains(result.Warnings, w => w.Contains(CaptureNaming.DefaultFileNameTemplate, StringComparison.Ordinal));
    }

    [Fact]
    public void SettingsCodec_Serialize_InvalidModelTemplate_NormalizesToDefault()
    {
        string json = SettingsCodec.Serialize(new AppSettings { FileNameTemplate = "bad/name" });
        Assert.Contains($"\"fileNameTemplate\": \"{CaptureNaming.DefaultFileNameTemplate}\"", json);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(CaptureNaming.DefaultFileNameTemplate, parsed.Settings.FileNameTemplate);
    }

    [Fact]
    public void SettingsCodec_SerializeDefault_IncludesDefaultTemplate()
    {
        string json = SettingsCodec.Serialize(AppSettings.Default);
        Assert.Contains("\"fileNameTemplate\": \"{type}_{yyyyMMdd}_{HHmmss}\"", json);
    }
}
