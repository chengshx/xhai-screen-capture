using System.Globalization;
using System.Windows.Media;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.App.Ui;

/// <summary>枚举本机已安装字体（WPF Fonts.SystemFontFamilies），生成中文显示名与用于匹配的别名集合。</summary>
internal static class UiFontCatalog
{
    private static IReadOnlyList<UiFontEntry>? _cache;

    public static IReadOnlyList<UiFontEntry> Installed => _cache ??= Load();

    public static UiFontResolution Resolve(string? requested) => UiFontResolver.Resolve(requested, Installed);

    private static IReadOnlyList<UiFontEntry> Load()
    {
        var entries = new List<UiFontEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (FontFamily family in Fonts.SystemFontFamilies)
            {
                string source = family.Source?.Trim() ?? string.Empty;
                if (source.Length == 0 || !seen.Add(source))
                {
                    continue;
                }

                var names = new List<string>();
                foreach (KeyValuePair<System.Windows.Markup.XmlLanguage, string> pair in family.FamilyNames)
                {
                    if (!string.IsNullOrWhiteSpace(pair.Value) && !names.Contains(pair.Value, StringComparer.OrdinalIgnoreCase))
                    {
                        names.Add(pair.Value);
                    }
                }

                string display = PickChineseName(family, names) ?? source;
                var aliases = new List<string>(names) { source, display };
                if (display != source)
                {
                    aliases.Add(source);
                }

                entries.Add(new UiFontEntry(source, display, aliases.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()));
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("ui-font enumerate installed fonts failed", ex);
        }

        entries.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, CultureInfo.GetCultureInfo("zh-CN"), CompareOptions.IgnoreCase));
        return entries;
    }

    private static string? PickChineseName(FontFamily family, IReadOnlyList<string> names)
    {
        foreach (string lang in new[] { "zh-CN", "zh-Hans", "zh-SG", "zh-TW", "zh-HK" })
        {
            System.Windows.Markup.XmlLanguage key = System.Windows.Markup.XmlLanguage.GetLanguage(lang);
            if (family.FamilyNames.TryGetValue(key, out string? localized) && !string.IsNullOrWhiteSpace(localized))
            {
                return localized;
            }
        }

        foreach (KeyValuePair<System.Windows.Markup.XmlLanguage, string> pair in family.FamilyNames)
        {
            string tag = pair.Key.IetfLanguageTag ?? string.Empty;
            if (tag.StartsWith("zh", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(pair.Value))
            {
                return pair.Value;
            }
        }

        foreach (string name in names)
        {
            if (ContainsCjk(name))
            {
                return name;
            }
        }

        return null;
    }

    private static bool ContainsCjk(string text)
    {
        foreach (char c in text)
        {
            if (c >= 0x3400 && c <= 0x9FFF)
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>界面字体运行时服务：解析设置值、切换全局字体、写日志。</summary>
internal static class UiFontService
{
    public static UiFontResolution Current { get; private set; } =
        UiFontResolver.Resolve(AppBrand.DefaultUiFont, Array.Empty<UiFontEntry>());

    public static UiFontResolution EnsureDefault() => Apply(AppBrand.DefaultUiFont, log: false);

    public static UiFontResolution Apply(string? requested, bool log = true)
    {
        UiFontResolution resolution = UiFontCatalog.Resolve(requested);
        Current = resolution;
        AppTheme.ApplyFontSource(resolution.EffectiveSource);
        if (log)
        {
            string notice = resolution.Notice is null ? string.Empty : $" notice=\"{resolution.Notice}\"";
            AppLog.Info($"ui-font requested=\"{resolution.Requested}\" effective=\"{resolution.EffectiveSource}\" display=\"{resolution.EffectiveDisplayName}\" fallback={resolution.IsFallback} installed={resolution.RequestedInstalled}{notice}");
        }

        return resolution;
    }
}
