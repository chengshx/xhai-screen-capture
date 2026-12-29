using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Tests;

public class V07DefaultsTests
{
    private static UiFontEntry Entry(string source, string display, params string[] aliases)
    {
        var all = new List<string> { source, display };
        all.AddRange(aliases);
        return new UiFontEntry(source, display, all.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    [Fact]
    public void Brand_V07_DefaultFontIsDengXian_AndTrayTooltipMentionsDoubleClickSettings()
    {
        Assert.Equal("0.15.0", AppBrand.Version);
        Assert.Equal("便捷截屏小工具 v0.15.0", AppBrand.AboutTitle);
        Assert.Equal("等线", AppBrand.DefaultUiFont);
        Assert.Equal("设置 - 便捷截屏小工具", AppBrand.WindowTitle("设置"));

        string tooltip = AppBrand.TrayTooltip("Alt+A");
        Assert.Contains("便捷截屏小工具", tooltip, StringComparison.Ordinal);
        Assert.Contains("Alt+A", tooltip, StringComparison.Ordinal);
        Assert.Contains("双击打开设置", tooltip, StringComparison.Ordinal);
        Assert.Contains("右键菜单", tooltip, StringComparison.Ordinal);

        Assert.Contains("双击托盘", AppBrand.TrayTooltipUnavailable, StringComparison.Ordinal);
        Assert.Contains("设置", AppBrand.TrayTooltipUnavailable, StringComparison.Ordinal);
    }

    [Fact]
    public void AppSettings_Default_UsesDengXian()
    {
        AppSettings defaults = AppSettings.Default;
        Assert.Equal("等线", defaults.UiFont);
        Assert.Equal(AppBrand.DefaultUiFont, AppSettings.DefaultUiFont);
        Assert.Equal(UiFontResolver.DefaultRequested, defaults.UiFont);
        Assert.True(defaults.ToolbarLabels);
        Assert.Equal(AppSettings.CurrentSettingsVersion, defaults.SettingsVersion);
    }

    [Fact]
    public void Parse_OldSavedYouYuan_IsPreservedWithoutForcedMigration()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "uiFont": "幼圆", "toolbarLabels": true }""");

        Assert.Empty(result.Warnings);
        Assert.Equal("幼圆", result.Settings.UiFont);
        Assert.True(result.Settings.ToolbarLabels);
    }

    [Fact]
    public void Resolve_Default_OnThisMachine_PrefersInstalledDengXian()
    {
        var yaHei = Entry("Microsoft YaHei", "微软雅黑", "Microsoft YaHei");
        var dengXian = Entry("DengXian", "等线", "DengXian");
        var catalog = new[] { yaHei, dengXian };

        UiFontResolution resolution = UiFontResolver.Resolve(null, catalog);

        Assert.Equal("等线", resolution.Requested);
        Assert.Equal("DengXian", resolution.EffectiveSource);
        Assert.Equal("等线", resolution.EffectiveDisplayName);
        Assert.False(resolution.IsFallback);
        Assert.True(resolution.RequestedInstalled);
        Assert.Null(resolution.Notice);
    }

    [Fact]
    public void Resolve_Default_MissingDengXian_FallsBackToYaHeiWithNotice()
    {
        var yaHei = Entry("Microsoft YaHei", "微软雅黑", "Microsoft YaHei");
        var catalog = new[] { yaHei };

        UiFontResolution resolution = UiFontResolver.Resolve(null, catalog);

        Assert.Equal("等线", resolution.Requested);
        Assert.True(resolution.IsFallback);
        Assert.Equal("Microsoft YaHei", resolution.EffectiveSource);
        Assert.Equal("本机未安装「等线」，当前使用 微软雅黑", resolution.Notice);
    }
}
