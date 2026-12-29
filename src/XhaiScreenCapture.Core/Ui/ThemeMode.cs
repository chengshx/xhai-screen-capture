using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Ui;

/// <summary>v0.20 界面主题：浅色（默认，风格 A）/ 深色 / 跟随系统（Windows AppsUseLightTheme）。</summary>
public enum ThemeMode
{
    Light = 0,
    Dark = 1,
    System = 2,
}

/// <summary>主题模式设置值（light / dark / system）解析、规范化与展示名（纯逻辑）。</summary>
public static class ThemeModes
{
    public static IReadOnlyList<ThemeMode> All { get; } = Array.AsReadOnly(new[] { ThemeMode.Light, ThemeMode.Dark, ThemeMode.System });

    public static bool TryParse(string? value, out ThemeMode mode)
    {
        mode = ThemeMode.Light;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "light":
                mode = ThemeMode.Light;
                return true;
            case "dark":
                mode = ThemeMode.Dark;
                return true;
            case "system":
                mode = ThemeMode.System;
                return true;
            default:
                return false;
        }
    }

    public static string ToSettingsValue(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => "light",
        ThemeMode.Dark => "dark",
        ThemeMode.System => "system",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "未知主题模式。"),
    };

    public static string GetDisplayName(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => Loc.T("浅色"),
        ThemeMode.Dark => Loc.T("深色"),
        ThemeMode.System => Loc.T("跟随系统"),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "未知主题模式。"),
    };
}
