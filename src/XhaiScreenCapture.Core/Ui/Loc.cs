using System.Globalization;

namespace XhaiScreenCapture.Core.Ui;

/// <summary>
/// v0.21 集中式本地化入口：中文文案作为键；简体中文模式直接返回键（保持 v0.1–v0.20 所有文案/UIA 名不变），
/// English 模式从 UiStrings.En 查表翻译。所有界面静态文本、动态插值（Loc.F）与 UIA 名称均经由本类。
/// </summary>
public static class Loc
{
    public static UiLanguage Language { get; private set; } = UiLanguage.ZhCn;

    public static bool IsEnglish => Language == UiLanguage.EnUs;

    public static void SetLanguage(UiLanguage language) =>
        Language = Enum.IsDefined(language) ? language : UiLanguage.ZhCn;

    /// <summary>翻译普通文案（键为简体中文原文；中文模式原样返回）。</summary>
    public static string T(string zh)
    {
        if (Language != UiLanguage.EnUs)
        {
            return zh;
        }

        return UiStrings.En.TryGetValue(zh, out string? en) && !string.IsNullOrWhiteSpace(en) ? en : zh;
    }

    /// <summary>翻译带占位符的插值文案（FormattableString.Format 作为键，如 "共 {0} 条"）。</summary>
    public static string F(FormattableString value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Language != UiLanguage.EnUs)
        {
            return value.ToString(CultureInfo.CurrentCulture);
        }

        string template = value.Format;
        string? translated = null;
        if (!UiStrings.En.TryGetValue(template, out translated) || string.IsNullOrWhiteSpace(translated))
        {
            // 提取键时插值字符串的转义换行保留为 \n 文本；运行时 Format 为真实换行，做等效归一查找。
            string normalized = template.Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\r");
            if (!UiStrings.En.TryGetValue(normalized, out translated) || string.IsNullOrWhiteSpace(translated))
            {
                translated = template;
            }
        }

        return string.Format(CultureInfo.CurrentCulture, translated, value.GetArguments());
    }

    /// <summary>二选一文案（无需进入字典的极少数动态片段）。</summary>
    public static string P(string zh, string en) => Language == UiLanguage.EnUs ? en : zh;
}
