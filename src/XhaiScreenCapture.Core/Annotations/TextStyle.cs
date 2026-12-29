namespace XhaiScreenCapture.Core.Annotations;

/// <summary>v0.16 文字标注字号档位（DIP）：小 18 / 中 24（默认）/ 大 32。</summary>
public enum TextSize
{
    Small,
    Medium,
    Large,
}

/// <summary>v0.16 文字标注底色：无（默认，沿用文字颜色 + 阴影）/ 白底深字 / 黑底白字。</summary>
public enum TextBackground
{
    None,
    White,
    Black,
}

/// <summary>
/// v0.16 文字标注样式常量与设置值转换（纯逻辑，便于单测与设置页/编解码共用）。
/// 新建文字标注时记录当时的字号与底色；之后移动/编辑/撤销/重做都保持标注自身的字号与底色。
/// </summary>
public static class TextStyles
{
    public const double SmallFontDip = 18.0;
    public const double MediumFontDip = 24.0;
    public const double LargeFontDip = 32.0;

    /// <summary>行高 = 字号 × 1.35（与 v0.1–v0.15 单行高度系数一致，多行按行累加）。</summary>
    public const double LineHeightFactor = 1.35;

    /// <summary>带底色时文字四周的内边距与圆角（DIP），预览与导出共用。</summary>
    public const double BackgroundPaddingHorizontalDip = 10.0;
    public const double BackgroundPaddingVerticalDip = 6.0;
    public const double BackgroundCornerRadiusDip = 6.0;

    public static readonly IReadOnlyList<TextSize> AllSizes = Array.AsReadOnly(new[]
    {
        TextSize.Small,
        TextSize.Medium,
        TextSize.Large,
    });

    public static readonly IReadOnlyList<TextBackground> AllBackgrounds = Array.AsReadOnly(new[]
    {
        TextBackground.None,
        TextBackground.White,
        TextBackground.Black,
    });

    public static double GetFontDip(TextSize size) => size switch
    {
        TextSize.Small => SmallFontDip,
        TextSize.Medium => MediumFontDip,
        TextSize.Large => LargeFontDip,
        _ => MediumFontDip,
    };

    public static string ToSettingsValue(TextSize size) => size switch
    {
        TextSize.Small => "small",
        TextSize.Medium => "medium",
        TextSize.Large => "large",
        _ => "medium",
    };

    public static bool TryParseSize(string? value, out TextSize size)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "small":
                size = TextSize.Small;
                return true;
            case "medium":
                size = TextSize.Medium;
                return true;
            case "large":
                size = TextSize.Large;
                return true;
            default:
                size = TextSize.Medium;
                return false;
        }
    }

    public static string ToSettingsValue(TextBackground background) => background switch
    {
        TextBackground.None => "none",
        TextBackground.White => "white",
        TextBackground.Black => "black",
        _ => "none",
    };

    public static bool TryParseBackground(string? value, out TextBackground background)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "none":
                background = TextBackground.None;
                return true;
            case "white":
                background = TextBackground.White;
                return true;
            case "black":
                background = TextBackground.Black;
                return true;
            default:
                background = TextBackground.None;
                return false;
        }
    }

    /// <summary>规范化标注自身记录的字号：非有限值或超出 8–200 DIP 时回退默认 24 DIP（兼容旧标注默认值）。</summary>
    public static double NormalizeFontDip(double fontDip)
    {
        if (double.IsNaN(fontDip) || double.IsInfinity(fontDip) || fontDip < 8.0 || fontDip > 200.0)
        {
            return AnnotationMetrics.TextFontDip;
        }

        return fontDip;
    }

    /// <summary>把文本按换行拆分（兼容 \r\n、\r、\n）；无换行时返回单行。空文本返回空数组。</summary>
    public static IReadOnlyList<string> SplitLines(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<string>();
        }

        return text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');
    }

    /// <summary>把多行文本规范为 \n 换行并去首尾空白（保留内部空行）。</summary>
    public static string NormalizeMultilineText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return normalized.Trim();
    }
}
