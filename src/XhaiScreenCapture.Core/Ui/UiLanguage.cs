namespace XhaiScreenCapture.Core.Ui;

/// <summary>v0.21 界面语言：简体中文（默认）/ English。</summary>
public enum UiLanguage
{
    ZhCn = 0,
    EnUs = 1,
}

/// <summary>界面语言设置值（zh-CN / en-US）解析、规范化与展示名（纯逻辑）。</summary>
public static class UiLanguages
{
    public const string ChineseValue = "zh-CN";
    public const string EnglishValue = "en-US";

    public static IReadOnlyList<UiLanguage> All { get; } = Array.AsReadOnly(new[] { UiLanguage.ZhCn, UiLanguage.EnUs });

    public static bool TryParse(string? value, out UiLanguage language)
    {
        language = UiLanguage.ZhCn;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "zh-cn":
            case "zh_cn":
            case "zh":
                language = UiLanguage.ZhCn;
                return true;
            case "en-us":
            case "en_us":
            case "en":
                language = UiLanguage.EnUs;
                return true;
            default:
                return false;
        }
    }

    public static string ToSettingsValue(UiLanguage language) => language switch
    {
        UiLanguage.ZhCn => ChineseValue,
        UiLanguage.EnUs => EnglishValue,
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "未知界面语言。"),
    };

    /// <summary>语言自称（两种界面语言下均显示语言自身名称）。</summary>
    public static string GetNativeDisplayName(UiLanguage language) => language switch
    {
        UiLanguage.ZhCn => "简体中文",
        UiLanguage.EnUs => "English",
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "未知界面语言。"),
    };
}
