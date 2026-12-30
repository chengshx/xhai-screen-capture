using System.Globalization;

namespace XhaiScreenCapture.Core.Annotations;

/// <summary>HSV 颜色（H 0–360 度，S/V 0–1），用于自定义颜色选择器。</summary>
public readonly record struct HsvColor(double Hue, double Saturation, double Value)
{
    public static HsvColor FromRgb(RgbColor color)
    {
        double r = color.R / 255.0;
        double g = color.G / 255.0;
        double b = color.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;

        double hue;
        if (delta <= 1e-9)
        {
            hue = 0;
        }
        else if (max == r)
        {
            hue = 60 * (((g - b) / delta) % 6);
        }
        else if (max == g)
        {
            hue = 60 * (((b - r) / delta) + 2);
        }
        else
        {
            hue = 60 * (((r - g) / delta) + 4);
        }

        if (hue < 0)
        {
            hue += 360;
        }

        double saturation = max <= 1e-9 ? 0 : delta / max;
        return new HsvColor(hue, saturation, max);
    }

    public RgbColor ToRgb()
    {
        double hue = Hue % 360;
        if (hue < 0)
        {
            hue += 360;
        }

        double s = Math.Clamp(Saturation, 0, 1);
        double v = Math.Clamp(Value, 0, 1);
        double c = v * s;
        double x = c * (1 - Math.Abs(((hue / 60) % 2) - 1));
        double m = v - c;

        double r1;
        double g1;
        double b1;
        if (hue < 60)
        {
            (r1, g1, b1) = (c, x, 0);
        }
        else if (hue < 120)
        {
            (r1, g1, b1) = (x, c, 0);
        }
        else if (hue < 180)
        {
            (r1, g1, b1) = (0, c, x);
        }
        else if (hue < 240)
        {
            (r1, g1, b1) = (0, x, c);
        }
        else if (hue < 300)
        {
            (r1, g1, b1) = (x, 0, c);
        }
        else
        {
            (r1, g1, b1) = (c, 0, x);
        }

        static byte ToByte(double value) => (byte)Math.Clamp((int)Math.Round(value * 255, MidpointRounding.AwayFromZero), 0, 255);
        return new RgbColor(ToByte(r1 + m), ToByte(g1 + m), ToByte(b1 + m));
    }
}

/// <summary>HEX 颜色解析/规范化（#RRGGBB，大小写不敏感；输出统一大写 #RRGGBB）。</summary>
public static class ColorHexRules
{
    public const string FormatExample = "#7C3AED";

    public static bool TryNormalize(string? raw, out string normalized, out RgbColor color)
    {
        normalized = string.Empty;
        color = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string s = raw.Trim();
        if (s.StartsWith('#'))
        {
            s = s[1..];
        }

        if (s.Length != 6)
        {
            return false;
        }

        for (int i = 0; i < 6; i++)
        {
            if (!Uri.IsHexDigit(s[i]))
            {
                return false;
            }
        }

        if (!uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value))
        {
            return false;
        }

        color = new RgbColor((byte)((value >> 16) & 0xFF), (byte)((value >> 8) & 0xFF), (byte)(value & 0xFF));
        normalized = color.ToHex();
        return true;
    }

    public static bool TryParseRgbComponent(string? raw, out byte value)
    {
        value = 0;
        if (!int.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            || parsed < 0 || parsed > 255)
        {
            return false;
        }

        value = (byte)parsed;
        return true;
    }
}

/// <summary>
/// v0.24 自定义标注颜色与最近使用颜色列表（纯逻辑）：
/// - 当前自定义颜色缺省为 #7C3AED；非法回退默认并标记；
/// - 最近使用列表在 settings.json 中以逗号分隔的 #RRGGBB 存储，最多 5 个、去重、保留最近在前；
/// - 非法列表整体回退为空，旧配置缺省为空（向后兼容）。
/// </summary>
public static class CustomColorRules
{
    public const string DefaultCustomColorHex = "#7C3AED";
    public const int MaxRecentColors = 5;
    public static readonly RgbColor DefaultCustomColor = new(0x7C, 0x3A, 0xED);

    public static bool TryNormalizeCustomColor(string? raw, out string normalized)
    {
        if (ColorHexRules.TryNormalize(raw, out normalized, out _))
        {
            return true;
        }

        normalized = DefaultCustomColorHex;
        return false;
    }

    public static RgbColor ParseCustomColor(string? raw)
    {
        if (ColorHexRules.TryNormalize(raw, out _, out RgbColor color))
        {
            return color;
        }

        return DefaultCustomColor;
    }

    /// <summary>规范化最近颜色列表（逗号分隔，最多 5 个，去重保留最近在前）；任一非法项返回 false 且输出空列表。</summary>
    public static bool TryNormalizeRecentColors(string? raw, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        var colors = new List<RgbColor>();
        foreach (string token in raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!ColorHexRules.TryNormalize(token, out _, out RgbColor color))
            {
                normalized = string.Empty;
                return false;
            }

            if (!colors.Contains(color))
            {
                colors.Add(color);
            }
        }

        if (colors.Count > MaxRecentColors)
        {
            colors = colors.Take(MaxRecentColors).ToList();
        }

        normalized = FormatRecentColors(colors);
        return true;
    }

    public static IReadOnlyList<RgbColor> ParseRecentColors(string? raw)
    {
        if (!TryNormalizeRecentColors(raw, out string normalized) || normalized.Length == 0)
        {
            return Array.Empty<RgbColor>();
        }

        var list = new List<RgbColor>();
        foreach (string token in normalized.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (ColorHexRules.TryNormalize(token, out _, out RgbColor color))
            {
                list.Add(color);
            }
        }

        return list;
    }

    public static string FormatRecentColors(IEnumerable<RgbColor> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        var unique = new List<RgbColor>();
        foreach (RgbColor color in colors)
        {
            if (!unique.Contains(color))
            {
                unique.Add(color);
            }

            if (unique.Count >= MaxRecentColors)
            {
                break;
            }
        }

        return string.Join(",", unique.Select(color => color.ToHex()));
    }

    /// <summary>把新选颜色加入最近列表头部（去重，最多 5 个）。</summary>
    public static IReadOnlyList<RgbColor> AddRecent(IReadOnlyList<RgbColor>? existing, RgbColor color)
    {
        var list = new List<RgbColor> { color };
        if (existing is not null)
        {
            foreach (RgbColor item in existing)
            {
                if (item != color && list.Count < MaxRecentColors)
                {
                    list.Add(item);
                }
            }
        }

        return list;
    }
}
