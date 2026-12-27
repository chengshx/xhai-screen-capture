using System.Globalization;

namespace XhaiScreenCapture.Core.Annotations;

/// <summary>与 UI 框架无关的 24 位 RGB 颜色。</summary>
public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public static readonly RgbColor Red = new(0xFF, 0x3B, 0x30);
    public static readonly RgbColor Yellow = new(0xFF, 0xD6, 0x0A);
    public static readonly RgbColor Green = new(0x34, 0xC7, 0x59);
    public static readonly RgbColor Blue = new(0x0A, 0x84, 0xFF);
    public static readonly RgbColor White = new(0xFF, 0xFF, 0xFF);

    /// <summary>工具栏颜色顺序：红、黄、绿、蓝、白。</summary>
    public static IReadOnlyList<RgbColor> Palette { get; } = new[] { Red, Yellow, Green, Blue, White };

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    /// <summary>放大镜/取色提示使用的 RGB 文本，例如 "RGB(255, 59, 48)"。</summary>
    public string ToRgbString() => $"RGB({R}, {G}, {B})";

    public static RgbColor FromHex(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            throw new FormatException("颜色字符串不能为空。");
        }

        var s = hex.Trim();
        if (s.StartsWith('#'))
        {
            s = s[1..];
        }

        if (s.Length != 6 || !uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value))
        {
            throw new FormatException($"无效的颜色值：{hex}");
        }

        return new RgbColor((byte)((value >> 16) & 0xFF), (byte)((value >> 8) & 0xFF), (byte)(value & 0xFF));
    }
}
