using Xunit;
using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace XhaiScreenCapture.Tests;

public class V21UiLanguageTests
{
    [Fact]
    public void Defaults_UiLanguage_IsZhCn()
    {
        Assert.Equal(UiLanguage.ZhCn, AppSettings.Default.UiLanguage);
        Assert.Equal(new[] { UiLanguage.ZhCn, UiLanguage.EnUs }, UiLanguages.All);
        Assert.Equal("zh-CN", UiLanguages.ToSettingsValue(UiLanguage.ZhCn));
        Assert.Equal("en-US", UiLanguages.ToSettingsValue(UiLanguage.EnUs));
        Assert.Equal("简体中文", UiLanguages.GetNativeDisplayName(UiLanguage.ZhCn));
        Assert.Equal("English", UiLanguages.GetNativeDisplayName(UiLanguage.EnUs));
    }

    [Theory]
    [InlineData("zh-CN", UiLanguage.ZhCn)]
    [InlineData("zh-cn", UiLanguage.ZhCn)]
    [InlineData("ZH_CN", UiLanguage.ZhCn)]
    [InlineData("zh", UiLanguage.ZhCn)]
    [InlineData("en-US", UiLanguage.EnUs)]
    [InlineData("EN-us", UiLanguage.EnUs)]
    [InlineData("en_us", UiLanguage.EnUs)]
    [InlineData("en", UiLanguage.EnUs)]
    public void TryParse_Valid_IsCaseInsensitive(string raw, UiLanguage expected)
    {
        Assert.True(UiLanguages.TryParse(raw, out UiLanguage language));
        Assert.Equal(expected, language);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("fr-FR")]
    [InlineData("zh-TW")]
    [InlineData("english")]
    [InlineData("0")]
    public void TryParse_Invalid_ReturnsFalseAndZhCn(string? raw)
    {
        Assert.False(UiLanguages.TryParse(raw, out UiLanguage language));
        Assert.Equal(UiLanguage.ZhCn, language);
    }

    [Theory]
    [InlineData("zh-CN", UiLanguage.ZhCn)]
    [InlineData("EN-us", UiLanguage.EnUs)]
    public void Parse_ValidUiLanguage_Normalizes(string raw, UiLanguage expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "uiLanguage": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.UiLanguage);
    }

    [Theory]
    [InlineData("\"fr-FR\"")]
    [InlineData("\"\"")]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_InvalidUiLanguage_FallsBackToZhCnWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "uiLanguage": {{jsonValue}} }""");
        Assert.Equal(UiLanguage.ZhCn, result.Settings.UiLanguage);
        Assert.Contains(result.Warnings, w => w.Contains("uiLanguage", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_LegacyV020WithoutUiLanguage_UsesZhCnWithoutWarnings()
    {
        const string legacy = """
        {
          "settingsVersion": 2,
          "hotkey": "Alt+A",
          "uiFont": "等线",
          "themeMode": "dark",
          "imageHostTrigger": "never"
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.Equal(UiLanguage.ZhCn, result.Settings.UiLanguage);
        Assert.Equal(ThemeMode.Dark, result.Settings.ThemeMode);
    }

    [Theory]
    [InlineData(UiLanguage.ZhCn, "zh-CN")]
    [InlineData(UiLanguage.EnUs, "en-US")]
    public void SerializeAndParse_RoundTrip(UiLanguage language, string expectedJsonValue)
    {
        string json = SettingsCodec.Serialize(AppSettings.Default with { UiLanguage = language });
        Assert.Contains($"\"uiLanguage\":\"{expectedJsonValue}\"", json.Replace(" ", string.Empty), StringComparison.Ordinal);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(language, parsed.Settings.UiLanguage);
    }

    [Fact]
    public void Serialize_UndefinedUiLanguage_WritesZhCn()
    {
        string json = SettingsCodec.Serialize(AppSettings.Default with { UiLanguage = (UiLanguage)99 });
        Assert.Contains("\"uiLanguage\":\"zh-CN\"", json.Replace(" ", string.Empty), StringComparison.Ordinal);
        Assert.Equal(UiLanguage.ZhCn, SettingsCodec.Parse(json).Settings.UiLanguage);
    }

    [Fact]
    public void Dictionary_ZhAndEn_HaveIdenticalNonEmptyKeys()
    {
        Assert.True(UiStrings.En.Count > 700);
        Assert.Equal(UiStrings.Zh.Keys.OrderBy(k => k, StringComparer.Ordinal), UiStrings.En.Keys.OrderBy(k => k, StringComparer.Ordinal));
        foreach ((string key, string value) in UiStrings.En)
        {
            Assert.False(string.IsNullOrWhiteSpace(key));
            Assert.False(string.IsNullOrWhiteSpace(value));
            Assert.Equal(key, UiStrings.Zh[key]);
        }
    }

    [Fact]
    public void Loc_DefaultsToChinese_AndSwitchesToEnglish()
    {
        UiLanguage original = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.ZhCn);
            Assert.Equal("保存", Loc.T("保存"));
            Assert.Equal("共 3 条", Loc.F($"共 {3} 条"));

            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.True(Loc.IsEnglish);
            Assert.Equal("Save", Loc.T("保存"));
            Assert.Equal("3 items", Loc.F($"共 {3} 条"));
            Assert.Equal("Screenshot", Loc.T("截图"));
            Assert.Equal("Xhai unknown key", Loc.T("Xhai unknown key"));
            Assert.Equal("en", Loc.P("中文", "en"));
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }

    [Fact]
    public void Loc_F_FormatsNewlinesAndMultipleArguments()
    {
        UiLanguage original = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.Equal("Xhai Screen Capture failed to start:\n", Loc.F($"{AppBrand.Name}启动失败：\n"));
            Assert.Equal("Recognized: 2 lines, 28 characters · language en-US", Loc.F($"识别完成：{2} 行、{28} 个字符 · 语言 {"en-US"}{""}"));
            Assert.Equal("v0.23.0 · by chengshx", Loc.F($"v{AppBrand.Version} · 作者 {AppBrand.Author}"));
            Assert.Equal("Version 0.23.0 · by chengshx", Loc.F($"版本 {AppBrand.Version} · 作者 {AppBrand.Author}"));
            Assert.Equal("Screenshot (Alt+A)", Loc.F($"截图 ({AppBrand.Name})").Replace("Xhai Screen Capture", "Alt+A"));
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }

    [Fact]
    public void BrandAndWindowTitle_FollowLanguage()
    {
        UiLanguage original = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.ZhCn);
            Assert.Equal("便捷截屏小工具", AppBrand.Name);
            Assert.Equal("设置 - 便捷截屏小工具", AppBrand.WindowTitle("设置"));

            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.Equal("Xhai Screen Capture", AppBrand.Name);
            Assert.Equal("Settings - Xhai Screen Capture", AppBrand.WindowTitle("设置"));
            Assert.Equal("Xhai Screen Capture v0.23.0", AppBrand.AboutTitle);
            Assert.Contains("Xhai Screen Capture", AppBrand.TrayTooltip("Alt+A"));
            Assert.Contains("Settings", AppBrand.TrayTooltip("Alt+A"));
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }

    [Fact]
    public void FeatureCatalog_EnglishVersion_HasEnglishGroupsAndItems()
    {
        UiLanguage original = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.ZhCn);
            Assert.Equal(4, FeatureCatalog.Groups.Count);
            Assert.Contains("截图方式", FeatureCatalog.AllText);
            Assert.Contains("界面语言", FeatureCatalog.AllText);

            Loc.SetLanguage(UiLanguage.EnUs);
            IReadOnlyList<FeatureGroup> groups = FeatureCatalog.Groups;
            Assert.Equal(4, groups.Count);
            Assert.Equal("Capture methods", groups[0].Title);
            Assert.Equal("Annotation tools", groups[1].Title);
            Assert.Equal("Output & efficiency", groups[2].Title);
            Assert.Equal("Application & appearance", groups[3].Title);
            Assert.Contains("Interface language", FeatureCatalog.AllText);
            foreach (string line in FeatureCatalog.AllText.Split('\n'))
            {
                Assert.False(string.IsNullOrWhiteSpace(line));
                Assert.DoesNotContain(line, c => c >= '\u4e00' && c <= '\u9fff');
            }
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }

    [Fact]
    public void FileNameTypeAndPrefixes_FollowLanguage()
    {
        UiLanguage original = Loc.Language;
        try
        {
            DateTime t = new(2026, 12, 30, 1, 2, 3);
            Loc.SetLanguage(UiLanguage.ZhCn);
            Assert.Equal("截图", CaptureNaming.GetTypeLabel(CaptureFileType.Screenshot));
            Assert.Equal("截图_20261230_010203.png", CaptureNaming.FormatFileName(t, CaptureFileType.Screenshot, null, 1));
            Assert.Equal("贴图_20261230_010203.png", CaptureNaming.FormatPinPngFileName(t));

            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.Equal("Screenshot", CaptureNaming.GetTypeLabel(CaptureFileType.Screenshot));
            Assert.Equal("Long", CaptureNaming.GetTypeLabel(CaptureFileType.LongScreenshot));
            Assert.Equal("Pin", CaptureNaming.GetTypeLabel(CaptureFileType.Pin));
            Assert.Equal("Screenshot_20261230_010203.png", CaptureNaming.FormatFileName(t, CaptureFileType.Screenshot, null, 1));
            Assert.Equal("Long_20261230_010203.png", CaptureNaming.FormatFileName(t, CaptureFileType.LongScreenshot, null, 1));
            Assert.Equal("Pin_20261230_010203.png", CaptureNaming.FormatFileName(t, CaptureFileType.Pin, null, 1));
            Assert.Equal("Screenshot_20261230_010203.png", CaptureNaming.FormatPngFileName(t));
            Assert.Equal("Pin_20261230_010203.png", CaptureNaming.FormatPinPngFileName(t));
            Assert.Equal("Long_20261230_010203.png", CaptureNaming.FormatLongPngFileName(t));
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }

    [Fact]
    public void CoreDisplayNames_FollowLanguage()
    {
        UiLanguage original = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.ZhCn);
            Assert.Equal("PNG 图片 (*.png)|*.png", SaveFormats.GetDialogFilter(SaveFormat.Png));
            Assert.Equal("低", ImageQualities.GetDisplayName(ImageQuality.Low));
            Assert.Equal("保存后", ActionTriggers.GetDisplayName(CustomCommandTrigger.AfterSave));
            Assert.Equal("截图热键", HotkeySetRules.GetSlotDisplayName(HotkeySlot.Primary));
            Assert.Equal("手机号", SensitiveKinds.ToDisplayName(SensitiveKind.Phone));
            Assert.Equal("浅色", ThemeModes.GetDisplayName(ThemeMode.Light));

            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.Equal("PNG image (*.png)|*.png", SaveFormats.GetDialogFilter(SaveFormat.Png));
            Assert.Equal("JPG image (*.jpg)|*.jpg", SaveFormats.GetDialogFilter(SaveFormat.Jpg));
            Assert.Equal("WebP image (*.webp)|*.webp", SaveFormats.GetDialogFilter(SaveFormat.Webp));
            Assert.Equal("Low", ImageQualities.GetDisplayName(ImageQuality.Low));
            Assert.Equal("Medium", ImageQualities.GetDisplayName(ImageQuality.Medium));
            Assert.Equal("High", ImageQualities.GetDisplayName(ImageQuality.High));
            Assert.Equal("After save", ActionTriggers.GetDisplayName(CustomCommandTrigger.AfterSave));
            Assert.Equal("After copy", ActionTriggers.GetDisplayName(CustomCommandTrigger.AfterCopy));
            Assert.Equal("After save and copy", ActionTriggers.GetDisplayName(CustomCommandTrigger.AfterSaveAndCopy));
            Assert.Equal("Never", ActionTriggers.GetDisplayName(ImageHostTrigger.Never));
            Assert.Equal("Screenshot hotkey", HotkeySetRules.GetSlotDisplayName(HotkeySlot.Primary));
            Assert.Equal("Fullscreen hotkey", HotkeySetRules.GetSlotShortName(HotkeySlot.Fullscreen));
            Assert.Equal("Phone number", SensitiveKinds.ToDisplayName(SensitiveKind.Phone));
            Assert.Equal("Bank card number", SensitiveKinds.ToDisplayName(SensitiveKind.BankCard));
            Assert.Equal("Light", ThemeModes.GetDisplayName(ThemeMode.Light));
            Assert.Equal("Dark", ThemeModes.GetDisplayName(ThemeMode.Dark));
            Assert.Equal("Follow system", ThemeModes.GetDisplayName(ThemeMode.System));
            Assert.Equal("Simplified Chinese (zh-Hans-CN)", OcrLanguageModes.ToDisplayName(OcrLanguageMode.ChineseSimplified));
            Assert.Equal("English (en-US)", OcrLanguageModes.ToDisplayName(OcrLanguageMode.English));
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }
}
