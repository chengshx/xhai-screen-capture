using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Ocr;

/// <summary>v0.17 OCR 识别语言设置：自动（中文优先，默认）/ 简体中文 / 英文。</summary>
public enum OcrLanguageMode
{
    Auto,
    ChineseSimplified,
    English,
}

/// <summary>
/// OCR 语言档位与设置值转换（纯逻辑）：
/// 设置字符串规范值为 auto / zh-Hans-CN / en-US；缺失/非法回退 auto 并警告。
/// </summary>
public static class OcrLanguageModes
{
    public const string AutoValue = "auto";
    public const string ChineseSimplifiedValue = "zh-Hans-CN";
    public const string EnglishValue = "en-US";

    public static readonly IReadOnlyList<OcrLanguageMode> AllModes = Array.AsReadOnly(new[]
    {
        OcrLanguageMode.Auto,
        OcrLanguageMode.ChineseSimplified,
        OcrLanguageMode.English,
    });

    public static string ToSettingsValue(OcrLanguageMode mode) => mode switch
    {
        OcrLanguageMode.ChineseSimplified => ChineseSimplifiedValue,
        OcrLanguageMode.English => EnglishValue,
        _ => AutoValue,
    };

    public static bool TryParse(string? value, out OcrLanguageMode mode)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "auto":
            case "自动":
                mode = OcrLanguageMode.Auto;
                return true;
            case "zh-hans-cn":
            case "zh-hans":
            case "chinese":
            case "chinese-simplified":
            case "简体中文":
                mode = OcrLanguageMode.ChineseSimplified;
                return true;
            case "en-us":
            case "en":
            case "english":
            case "英文":
                mode = OcrLanguageMode.English;
                return true;
            default:
                mode = OcrLanguageMode.Auto;
                return false;
        }
    }

    public static string ToDisplayName(OcrLanguageMode mode) => mode switch
    {
        OcrLanguageMode.ChineseSimplified => Loc.T("简体中文 (zh-Hans-CN)"),
        OcrLanguageMode.English => Loc.T("英文 (en-US)"),
        _ => Loc.T("自动（中文优先）"),
    };

    /// <summary>显式语言模式对应的 BCP-47 语言标签；自动模式返回 null（由 OCR 服务按中文→英文选择）。</summary>
    public static string? ToLanguageTag(OcrLanguageMode mode) => mode switch
    {
        OcrLanguageMode.ChineseSimplified => ChineseSimplifiedValue,
        OcrLanguageMode.English => EnglishValue,
        _ => null,
    };
}

/// <summary>OCR 语言选择结果：Success=false 时 Error 说明无可用语言包。</summary>
public sealed record OcrLanguageSelection(
    bool Success,
    OcrLanguageMode Requested,
    string SelectedLanguageTag,
    bool UsedFallback,
    string? FallbackNotice,
    string? Error);

/// <summary>
/// OCR 语言选择纯逻辑（v0.17）：
/// - 自动：优先 zh-Hans-CN，其次 en-US；都没有则失败；
/// - 显式简体中文/英文：所选语言包存在则使用；未安装则回退自动（中文优先），并给出 FallbackNotice；
/// - 语言标签匹配忽略大小写与首尾空白。
/// </summary>
public static class OcrLanguagePlanner
{
    public const string ChineseTag = "zh-Hans-CN";
    public const string EnglishTag = "en-US";

    public static OcrLanguageSelection Select(OcrLanguageMode requested, IReadOnlyList<string>? availableTags)
    {
        var available = new List<string>();
        if (availableTags is not null)
        {
            foreach (string raw in availableTags)
            {
                string tag = (raw ?? string.Empty).Trim();
                if (tag.Length > 0 && !available.Contains(tag, StringComparer.OrdinalIgnoreCase))
                {
                    available.Add(tag);
                }
            }
        }

        string? autoTag = Find(available, ChineseTag) ?? Find(available, EnglishTag);
        string availableText = available.Count == 0 ? Loc.T("无") : string.Join(", ", available);

        if (requested == OcrLanguageMode.Auto)
        {
            if (autoTag is null)
            {
                return new OcrLanguageSelection(false, requested, string.Empty, false, null,
                    Loc.F($"未找到可用的 OCR 语言包（需要 {ChineseTag} 或 {EnglishTag}；已安装：[{availableText}]）。请在 Windows 设置中安装对应语言的 OCR 功能。"));
            }

            return new OcrLanguageSelection(true, requested, autoTag, false, null, null);
        }

        string requestedTag = requested == OcrLanguageMode.ChineseSimplified ? ChineseTag : EnglishTag;
        string? requestedFound = Find(available, requestedTag);
        if (requestedFound is not null)
        {
            return new OcrLanguageSelection(true, requested, requestedFound, false, null, null);
        }

        if (autoTag is not null)
        {
            string notice = Loc.F($"未安装所选 OCR 语言包（{OcrLanguageModes.ToDisplayName(requested)}），已回退自动识别（实际使用 {autoTag}）。");
            return new OcrLanguageSelection(true, requested, autoTag, true, notice, null);
        }

        return new OcrLanguageSelection(false, requested, string.Empty, true, null,
            Loc.F($"未安装所选 OCR 语言包（{OcrLanguageModes.ToDisplayName(requested)}），且没有可回退的 OCR 语言包（已安装：[{availableText}]）。请在 Windows 设置中安装 OCR 语言功能。"));
    }

    private static string? Find(List<string> available, string wanted)
    {
        foreach (string tag in available)
        {
            if (string.Equals(tag, wanted, StringComparison.OrdinalIgnoreCase))
            {
                return wanted;
            }
        }

        return null;
    }
}
