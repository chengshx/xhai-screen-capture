using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Tests;

public class V04BrandAndSettingsTests
{
    [Fact]
    public void Brand_And_Defaults_MatchV04Specification()
    {
        Assert.Equal("便捷截屏小工具", AppBrand.Name);
        Assert.Equal("0.24.0", AppBrand.Version);
        Assert.Equal("xhai-screen-capture", AppBrand.ProjectName);
        Assert.Equal("设置 - 便捷截屏小工具", AppBrand.WindowTitle("设置"));
        Assert.Equal("便捷截屏小工具 v0.24.0", AppBrand.AboutTitle);
        Assert.Equal("等线", AppBrand.DefaultUiFont);

        AppSettings defaults = AppSettings.Default;
        Assert.Equal("等线", defaults.UiFont);
        Assert.Equal("等线", AppSettings.DefaultUiFont);
        Assert.True(defaults.ToolbarLabels);
    }

    [Fact]
    public void Parse_V03File_DefaultsNewFieldsWithoutWarnings()
    {
        const string json = """
        {
          "hotkey": "Ctrl+Shift+F9",
          "saveDirectory": "D:\\Shots",
          "autostart": false,
          "magnifier": true,
          "snap": true,
          "snapThresholdPx": 12
        }
        """;

        SettingsParseResult result = SettingsCodec.Parse(json);

        Assert.Empty(result.Warnings);
        Assert.Equal("Ctrl+Shift+F9", result.Settings.Hotkey);
        Assert.Equal(12, result.Settings.SnapThresholdPx);
        Assert.Equal("等线", result.Settings.UiFont);
        Assert.True(result.Settings.ToolbarLabels);
        Assert.Equal(AppSettings.CurrentSettingsVersion, result.Settings.SettingsVersion);
    }

    [Fact]
    public void SerializeAndParse_V04Fields_RoundTripsAndNormalizes()
    {
        var settings = new AppSettings
        {
            Hotkey = "Alt+A",
            ToolbarLabels = true,
            UiFont = "  等线  ",
        };

        string json = SettingsCodec.Serialize(settings);

        Assert.Contains("\"toolbarLabels\": true", json);
        Assert.Contains("\"uiFont\": \"等线\"", json);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.True(parsed.Settings.ToolbarLabels);
        Assert.Equal("等线", parsed.Settings.UiFont);
        Assert.Equal(settings with { UiFont = "等线" }, parsed.Settings);
    }

    [Fact]
    public void Parse_NewFields_AreCaseInsensitive_AndKeepCompatibility()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "Hotkey": "alt+a", "UIFONT": "楷体", "TOOLBARLABELS": true }""");

        Assert.Empty(result.Warnings);
        Assert.Equal("Alt+A", result.Settings.Hotkey);
        Assert.Equal("楷体", result.Settings.UiFont);
        Assert.True(result.Settings.ToolbarLabels);
    }

    [Theory]
    [InlineData("""{ "uiFont": 123 }""")]
    [InlineData("""{ "uiFont": true }""")]
    [InlineData("""{ "uiFont": null }""")]
    [InlineData("""{ "uiFont": "" }""")]
    [InlineData("""{ "uiFont": "   " }""")]
    public void Parse_InvalidUiFont_FallsBackToDefaultWithWarning_AndKeepsValidFields(string json)
    {
        string withExtra = json.Insert(1, " \"toolbarLabels\": true,");
        SettingsParseResult result = SettingsCodec.Parse(withExtra);

        Assert.Equal("等线", result.Settings.UiFont);
        Assert.True(result.Settings.ToolbarLabels);
        Assert.Contains(result.Warnings, w => w.Contains("uiFont", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_TooLongOrControlCharUiFont_FallsBackWithWarning()
    {
        string tooLong = new string('字', AppSettings.MaxUiFontLength + 1);
        SettingsParseResult longResult = SettingsCodec.Parse($$"""{ "uiFont": "{{tooLong}}" }""");
        Assert.Equal("等线", longResult.Settings.UiFont);
        Assert.Contains(longResult.Warnings, w => w.Contains("uiFont", StringComparison.Ordinal));

        SettingsParseResult controlResult = SettingsCodec.Parse("""{ "uiFont": "楷\u0001体" }""");
        Assert.Equal("等线", controlResult.Settings.UiFont);
        Assert.Contains(controlResult.Warnings, w => w.Contains("uiFont", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_InvalidToolbarLabels_FallsBackTrueWithWarning_OnCurrentSchema()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "settingsVersion": 2, "toolbarLabels": "yes", "uiFont": "等线" }""");

        Assert.True(result.Settings.ToolbarLabels);
        Assert.Equal("等线", result.Settings.UiFont);
        Assert.Contains(result.Warnings, w => w.Contains("toolbarLabels", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Serialize_InvalidModelUiFont_NormalizesToDefault(string invalid)
    {
        string json = SettingsCodec.Serialize(new AppSettings { UiFont = invalid });

        Assert.Contains("\"uiFont\": \"等线\"", json);
        Assert.Contains("\"toolbarLabels\": true", json);
    }

    [Fact]
    public void Serialize_Default_WritesV04Fields()
    {
        string json = SettingsCodec.Serialize(AppSettings.Default);

        Assert.Contains("\"toolbarLabels\": true", json);
        Assert.Contains("\"uiFont\": \"等线\"", json);
        Assert.Equal(AppSettings.Default, SettingsCodec.Parse(json).Settings);
    }
}

public class UiFontResolverTests
{
    private static UiFontEntry Entry(string source, string display, params string[] aliases)
    {
        var all = new List<string> { source, display };
        all.AddRange(aliases);
        return new UiFontEntry(source, display, all.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static readonly UiFontEntry YaHei = Entry("Microsoft YaHei", "微软雅黑", "Microsoft YaHei");
    private static readonly UiFontEntry YaHeiUi = Entry("Microsoft YaHei UI", "Microsoft YaHei UI");
    private static readonly UiFontEntry DengXian = Entry("DengXian", "等线");
    private static readonly UiFontEntry KaiTi = Entry("KaiTi", "楷体");
    private static readonly UiFontEntry Segoe = Entry("Segoe UI", "Segoe UI");
    private static readonly UiFontEntry Arial = Entry("Arial", "Arial");

    [Fact]
    public void Resolve_MissingDefaultYouYuan_FallsBackToYaHei_WithExactNotice()
    {
        var catalog = new[] { DengXian, YaHei, Segoe, KaiTi };

        UiFontResolution result = UiFontResolver.Resolve("幼圆", catalog);

        Assert.Equal("幼圆", result.Requested);
        Assert.True(result.IsFallback);
        Assert.False(result.RequestedInstalled);
        Assert.Equal("Microsoft YaHei", result.EffectiveSource);
        Assert.Equal("微软雅黑", result.EffectiveDisplayName);
        Assert.Equal("本机未安装「幼圆」，当前使用 微软雅黑", result.Notice);
    }

    [Fact]
    public void Resolve_DefaultRequestAndNull_UseDengXianRequest()
    {
        UiFontResolution nullResult = UiFontResolver.Resolve(null, new[] { YaHei });
        Assert.Equal(UiFontResolver.DefaultRequested, nullResult.Requested);
        Assert.Equal("等线", nullResult.Requested);
        Assert.Equal("本机未安装「等线」，当前使用 微软雅黑", nullResult.Notice);

        UiFontResolution blankResult = UiFontResolver.Resolve("   ", new[] { YaHei });
        Assert.Equal(UiFontResolver.DefaultRequested, blankResult.Requested);
        Assert.True(blankResult.IsFallback);
    }

    [Fact]
    public void Resolve_DefaultDengXianInstalled_ResolvesWithoutFallback()
    {
        var catalog = new[] { YaHei, DengXian, Segoe };

        UiFontResolution nullResult = UiFontResolver.Resolve(null, catalog);
        Assert.Equal("等线", nullResult.Requested);
        Assert.False(nullResult.IsFallback);
        Assert.True(nullResult.RequestedInstalled);
        Assert.Equal("DengXian", nullResult.EffectiveSource);
        Assert.Equal("等线", nullResult.EffectiveDisplayName);
        Assert.Null(nullResult.Notice);

        UiFontResolution blankResult = UiFontResolver.Resolve("   ", catalog);
        Assert.Equal("DengXian", blankResult.EffectiveSource);
        Assert.False(blankResult.IsFallback);
    }

    [Theory]
    [InlineData("幼圆")]
    [InlineData("YouYuan")]
    [InlineData(" youyuan ")]
    [InlineData("SimYou")]
    public void Resolve_InstalledYouYuan_MatchesChineseAndEnglishAliases(string requested)
    {
        var youYuan = Entry("YouYuan", "幼圆", "YouYuan", "SimYou");
        var catalog = new[] { youYuan, YaHei };

        UiFontResolution result = UiFontResolver.Resolve(requested, catalog);

        Assert.False(result.IsFallback);
        Assert.True(result.RequestedInstalled);
        Assert.Equal("YouYuan", result.EffectiveSource);
        Assert.Equal("幼圆", result.EffectiveDisplayName);
        Assert.Null(result.Notice);
    }

    [Fact]
    public void Resolve_InstalledYouYuanEntryWithoutChineseAliases_StillMatchesDefaultFamily()
    {
        var youYuan = new UiFontEntry("YouYuan", "YouYuan", new[] { "YouYuan" });
        var catalog = new[] { youYuan, YaHei };

        UiFontResolution result = UiFontResolver.Resolve("幼圆", catalog);

        Assert.False(result.IsFallback);
        Assert.Equal("YouYuan", result.EffectiveSource);
        Assert.Equal("YouYuan", result.EffectiveDisplayName);
        Assert.Null(result.Notice);
    }

    [Theory]
    [InlineData("等线", "DengXian")]
    [InlineData("DengXian", "DengXian")]
    [InlineData("dengxian", "DengXian")]
    [InlineData("楷体", "KaiTi")]
    [InlineData(" 楷体 ", "KaiTi")]
    public void Resolve_InstalledFonts_MatchDisplayChineseOrEnglishSource(string requested, string expectedSource)
    {
        var catalog = new[] { YaHei, DengXian, KaiTi, Segoe };

        UiFontResolution result = UiFontResolver.Resolve(requested, catalog);

        Assert.False(result.IsFallback);
        Assert.True(result.RequestedInstalled);
        Assert.Equal(expectedSource, result.EffectiveSource);
        Assert.Null(result.Notice);
    }

    [Fact]
    public void Resolve_MissingCustomFont_FallsBackToYaHei_NoticeUsesRequestedValue()
    {
        var catalog = new[] { Segoe, YaHei, Arial };

        UiFontResolution result = UiFontResolver.Resolve("不存在字体", catalog);

        Assert.True(result.IsFallback);
        Assert.Equal("Microsoft YaHei", result.EffectiveSource);
        Assert.Equal("本机未安装「不存在字体」，当前使用 微软雅黑", result.Notice);
    }

    [Fact]
    public void Resolve_FallbackPreference_UsesYaHeiUiThenSegoeThenFirstThenBuiltinDefault()
    {
        UiFontResolution uiVariant = UiFontResolver.Resolve("幼圆", new[] { Arial, YaHeiUi, Segoe });
        Assert.Equal("Microsoft YaHei UI", uiVariant.EffectiveSource);
        Assert.Equal("本机未安装「幼圆」，当前使用 Microsoft YaHei UI", uiVariant.Notice);

        UiFontResolution segoe = UiFontResolver.Resolve("幼圆", new[] { Arial, Segoe, DengXian });
        Assert.Equal("Segoe UI", segoe.EffectiveSource);

        UiFontResolution first = UiFontResolver.Resolve("幼圆", new[] { Arial, KaiTi });
        Assert.Equal("Arial", first.EffectiveSource);
        Assert.Equal("本机未安装「幼圆」，当前使用 Arial", first.Notice);

        UiFontResolution empty = UiFontResolver.Resolve("幼圆", Array.Empty<UiFontEntry>());
        Assert.True(empty.IsFallback);
        Assert.Equal("Microsoft YaHei", empty.EffectiveSource);
        Assert.Equal("微软雅黑", empty.EffectiveDisplayName);
    }

    [Fact]
    public void Resolve_NullCatalog_TreatedAsEmpty()
    {
        UiFontResolution result = UiFontResolver.Resolve("等线", null);

        Assert.True(result.IsFallback);
        Assert.Equal("Microsoft YaHei", result.EffectiveSource);
        Assert.Equal("本机未安装「等线」，当前使用 微软雅黑", result.Notice);
    }

    [Fact]
    public void IsDefaultFamilyName_RecognizesAllDefaultAliasesCaseInsensitive()
    {
        Assert.True(UiFontResolver.IsDefaultFamilyName("幼圆"));
        Assert.True(UiFontResolver.IsDefaultFamilyName("YouYuan"));
        Assert.True(UiFontResolver.IsDefaultFamilyName(" youyuan "));
        Assert.True(UiFontResolver.IsDefaultFamilyName("SimYou"));
        Assert.False(UiFontResolver.IsDefaultFamilyName("微软雅黑"));
        Assert.False(UiFontResolver.IsDefaultFamilyName(null));
        Assert.False(UiFontResolver.IsDefaultFamilyName(""));
    }
}
