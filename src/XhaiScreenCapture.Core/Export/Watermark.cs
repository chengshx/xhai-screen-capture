using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Core.Export;

/// <summary>v0.16 文字水印位置：右下（默认）/ 左下 / 右上 / 左上 / 平铺。</summary>
public enum WatermarkPosition
{
    BottomRight,
    BottomLeft,
    TopRight,
    TopLeft,
    Tile,
}

/// <summary>v0.16 文字水印透明度档位：浅 25% / 中 45%（默认）/ 深 65%。</summary>
public enum WatermarkOpacity
{
    Light,
    Medium,
    Dark,
}

/// <summary>水印渲染参数快照（仅当启用且文字非空时由 AppSettings 生成）。</summary>
public sealed record WatermarkOptions(string Text, WatermarkPosition Position, WatermarkOpacity Opacity)
{
    public static WatermarkOptions? FromSettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return FromSettings(settings.WatermarkEnabled, settings.WatermarkText, settings.WatermarkPosition, settings.WatermarkOpacity);
    }

    public static WatermarkOptions? FromSettings(bool enabled, string? text, WatermarkPosition position, WatermarkOpacity opacity)
    {
        if (!enabled || string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        string normalized = TextStylesNormalize(text);
        if (normalized.Length == 0)
        {
            return null;
        }

        return new WatermarkOptions(
            normalized,
            Enum.IsDefined(position) ? position : WatermarkPosition.BottomRight,
            Enum.IsDefined(opacity) ? opacity : WatermarkOpacity.Medium);
    }

    private static string TextStylesNormalize(string text) => text.Trim();
}

/// <summary>
/// 水印布局纯逻辑（v0.16）：输出尺寸自适应字号/边距、透明度系数、四角锚点与平铺网格参数。
/// 所有尺寸均为输出位图的物理像素（导出位图固定 96 DPI，1 DIP = 1 px）。
/// - 字号 = clamp(round(min(w, h) × 0.03), 14, 72) px；
/// - 边距 = clamp(round(min(w, h) × 0.012), 16, 24) px；
/// - 透明度：浅 0.25 / 中 0.45 / 深 0.65；
/// - 平铺：文字旋转 -30°，水平间距 = ceil(文字宽 + 字号 × 2)，垂直间距 = ceil(行高 + 字号 × 2.2)，
///   相邻行水平错开半个间距，形成斜向重复网格。
/// </summary>
public static class WatermarkLayout
{
    public const double FontSizeRatio = 0.03;
    public const double MinFontSizePx = 14.0;
    public const double MaxFontSizePx = 72.0;
    public const double MarginRatio = 0.012;
    public const double MinMarginPx = 16.0;
    public const double MaxMarginPx = 24.0;
    public const double LightOpacity = 0.25;
    public const double MediumOpacity = 0.45;
    public const double DarkOpacity = 0.65;
    public const double TileRotationDegrees = -30.0;
    public const double TileHorizontalGapFactor = 2.0;
    public const double TileVerticalGapFactor = 2.2;

    public const string DefaultText = "便捷截屏小工具";
    public const string DefaultPositionValue = "bottom-right";
    public const string DefaultOpacityValue = "medium";

    public static readonly IReadOnlyList<WatermarkPosition> AllPositions = Array.AsReadOnly(new[]
    {
        WatermarkPosition.BottomRight,
        WatermarkPosition.BottomLeft,
        WatermarkPosition.TopRight,
        WatermarkPosition.TopLeft,
        WatermarkPosition.Tile,
    });

    public static readonly IReadOnlyList<WatermarkOpacity> AllOpacities = Array.AsReadOnly(new[]
    {
        WatermarkOpacity.Light,
        WatermarkOpacity.Medium,
        WatermarkOpacity.Dark,
    });

    public static double GetOpacityFactor(WatermarkOpacity opacity) => opacity switch
    {
        WatermarkOpacity.Light => LightOpacity,
        WatermarkOpacity.Medium => MediumOpacity,
        WatermarkOpacity.Dark => DarkOpacity,
        _ => MediumOpacity,
    };

    public static double GetFontSizePx(int widthPx, int heightPx)
    {
        int min = Math.Max(0, Math.Min(widthPx, heightPx));
        return Math.Clamp(Math.Round(min * FontSizeRatio, MidpointRounding.AwayFromZero), MinFontSizePx, MaxFontSizePx);
    }

    public static double GetMarginPx(int widthPx, int heightPx)
    {
        int min = Math.Max(0, Math.Min(widthPx, heightPx));
        return Math.Clamp(Math.Round(min * MarginRatio, MidpointRounding.AwayFromZero), MinMarginPx, MaxMarginPx);
    }

    /// <summary>计算非平铺水印左上角（文字绘制原点），使文字框紧贴对应角落并保留 margin 边距。</summary>
    public static (double X, double Y) GetCornerOrigin(
        WatermarkPosition position,
        int outputWidthPx,
        int outputHeightPx,
        double textWidthPx,
        double textHeightPx,
        double marginPx)
    {
        if (position == WatermarkPosition.Tile)
        {
            return (0, 0);
        }

        bool left = position is WatermarkPosition.BottomLeft or WatermarkPosition.TopLeft;
        bool top = position is WatermarkPosition.TopLeft or WatermarkPosition.TopRight;
        double x = left ? marginPx : outputWidthPx - marginPx - textWidthPx;
        double y = top ? marginPx : outputHeightPx - marginPx - textHeightPx;
        return (x, y);
    }

    /// <summary>平铺网格步长：水平步长以文字宽为准，垂直步长以文字高（= 字号）为准，间距随字号缩放。</summary>
    public static (double StepX, double StepY) GetTileStep(double textWidthPx, double fontSizePx)
    {
        double font = Math.Max(1, fontSizePx);
        double textWidth = Math.Max(0, textWidthPx);
        double stepX = Math.Ceiling(textWidth + font * TileHorizontalGapFactor);
        double stepY = Math.Ceiling(font + font * TileVerticalGapFactor);
        return (Math.Max(1, stepX), Math.Max(1, stepY));
    }

    public static string ToSettingsValue(WatermarkPosition position) => position switch
    {
        WatermarkPosition.BottomRight => "bottom-right",
        WatermarkPosition.BottomLeft => "bottom-left",
        WatermarkPosition.TopRight => "top-right",
        WatermarkPosition.TopLeft => "top-left",
        WatermarkPosition.Tile => "tile",
        _ => "bottom-right",
    };

    public static bool TryParsePosition(string? value, out WatermarkPosition position)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "bottom-right":
                position = WatermarkPosition.BottomRight;
                return true;
            case "bottom-left":
                position = WatermarkPosition.BottomLeft;
                return true;
            case "top-right":
                position = WatermarkPosition.TopRight;
                return true;
            case "top-left":
                position = WatermarkPosition.TopLeft;
                return true;
            case "tile":
                position = WatermarkPosition.Tile;
                return true;
            default:
                position = WatermarkPosition.BottomRight;
                return false;
        }
    }

    public static string ToSettingsValue(WatermarkOpacity opacity) => opacity switch
    {
        WatermarkOpacity.Light => "light",
        WatermarkOpacity.Medium => "medium",
        WatermarkOpacity.Dark => "dark",
        _ => "medium",
    };

    public static bool TryParseOpacity(string? value, out WatermarkOpacity opacity)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "light":
                opacity = WatermarkOpacity.Light;
                return true;
            case "medium":
                opacity = WatermarkOpacity.Medium;
                return true;
            case "dark":
                opacity = WatermarkOpacity.Dark;
                return true;
            default:
                opacity = WatermarkOpacity.Medium;
                return false;
        }
    }
}
