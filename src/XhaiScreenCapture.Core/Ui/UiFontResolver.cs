using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Ui;

/// <summary>本机已安装字体的一个条目：Source 为 WPF/系统族名，DisplayName 优先中文名，Aliases 含所有本地化名。</summary>
public sealed record UiFontEntry(string Source, string DisplayName, IReadOnlyList<string> Aliases);

/// <summary>界面字体解析结果：Requested 为设置值，Effective* 为实际可用字体，IsFallback 表示请求字体未安装。</summary>
public sealed record UiFontResolution(
    string Requested,
    string EffectiveSource,
    string EffectiveDisplayName,
    bool IsFallback,
    bool RequestedInstalled,
    string? Notice);

/// <summary>
/// 界面字体解析纯逻辑（不依赖 WPF）：
/// - 默认请求值为「等线」（v0.7 起；匹配时认中文名/英文族名及其它已安装本地化名/族名，忽略大小写）；
/// - 保留对「幼圆 / YouYuan / SimYou」的兼容匹配（旧 settings.json 保存的幼圆仍按原逻辑解析与回退）；
/// - 请求字体不存在时回退到安全默认（优先「微软雅黑 / Microsoft YaHei」，其次 Microsoft YaHei UI、Segoe UI、任意已安装字体），
///   并给出「本机未安装「{请求字体}」，当前使用 微软雅黑」提示；
/// - 空值按默认「等线」处理；以后安装对应字体后目录出现即自动生效。
/// </summary>
public static class UiFontResolver
{
    public const string DefaultRequested = AppBrand.DefaultUiFont;
    public const string DefaultFallbackSource = "Microsoft YaHei";
    public const string DefaultFallbackDisplayName = "微软雅黑";

    private static readonly string[] DefaultFamilyAliases = { "幼圆", "YouYuan", "SimYou" };
    private static readonly string[] FallbackSourceOrder = { "Microsoft YaHei", "Microsoft YaHei UI", "Segoe UI" };

    public static bool IsDefaultFamilyName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        string trimmed = name.Trim();
        foreach (string alias in DefaultFamilyAliases)
        {
            if (string.Equals(trimmed, alias, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static UiFontResolution Resolve(string? requested, IReadOnlyList<UiFontEntry>? installed)
    {
        string wanted = string.IsNullOrWhiteSpace(requested) ? DefaultRequested : requested.Trim();
        IReadOnlyList<UiFontEntry> catalog = installed ?? Array.Empty<UiFontEntry>();

        UiFontEntry? direct = FindInstalled(wanted, catalog);
        if (direct is not null)
        {
            return new UiFontResolution(wanted, direct.Source, direct.DisplayName, IsFallback: false, RequestedInstalled: true, Notice: null);
        }

        UiFontEntry? fallback = PickFallback(catalog);
        string fallbackSource = fallback?.Source ?? DefaultFallbackSource;
        string fallbackDisplay = fallback?.DisplayName ?? DefaultFallbackDisplayName;
        string notice = Loc.F($"本机未安装「{wanted}」，当前使用 {fallbackDisplay}");
        return new UiFontResolution(
            wanted,
            fallbackSource,
            fallbackDisplay,
            IsFallback: true,
            RequestedInstalled: false,
            Notice: notice);
    }

    private static UiFontEntry? FindInstalled(string wanted, IReadOnlyList<UiFontEntry> catalog)
    {
        // 请求的是旧默认族别名（幼圆 / YouYuan / SimYou）时，任何以其中任一别名注册的已安装字体都算匹配（兼容旧配置）。
        bool wantsDefaultFamily = IsDefaultFamilyName(wanted);

        foreach (UiFontEntry entry in catalog)
        {
            if (Matches(entry, wanted))
            {
                return entry;
            }

            if (wantsDefaultFamily && EntryHasDefaultFamilyAlias(entry))
            {
                return entry;
            }
        }

        return null;
    }

    private static bool Matches(UiFontEntry entry, string wanted)
    {
        if (string.Equals(entry.Source?.Trim(), wanted, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(entry.DisplayName?.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (entry.Aliases is not null)
        {
            foreach (string alias in entry.Aliases)
            {
                if (string.Equals(alias?.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool EntryHasDefaultFamilyAlias(UiFontEntry entry)
    {
        if (entry.Aliases is not null)
        {
            foreach (string alias in entry.Aliases)
            {
                if (IsDefaultFamilyName(alias))
                {
                    return true;
                }
            }
        }

        return IsDefaultFamilyName(entry.Source) || IsDefaultFamilyName(entry.DisplayName);
    }

    private static UiFontEntry? PickFallback(IReadOnlyList<UiFontEntry> catalog)
    {
        foreach (string wantedSource in FallbackSourceOrder)
        {
            foreach (UiFontEntry entry in catalog)
            {
                if (string.Equals(entry.Source?.Trim(), wantedSource, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entry.DisplayName?.Trim(), wantedSource, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }
        }

        // 再尝试按本地化中文名「微软雅黑」匹配。
        foreach (UiFontEntry entry in catalog)
        {
            if (entry.Aliases is not null && entry.Aliases.Any(a => string.Equals(a?.Trim(), DefaultFallbackDisplayName, StringComparison.Ordinal)))
            {
                return entry;
            }
        }

        return catalog.Count > 0 ? catalog[0] : null;
    }
}
