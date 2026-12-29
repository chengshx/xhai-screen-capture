using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.Core.Export;

namespace XhaiScreenCapture.App.Rendering;

/// <summary>
/// v0.16 文字水印渲染器：只在输出合成阶段调用（复制/保存/长截图/贴图/全屏/固定区域/历史/自动保存共用），
/// 覆盖层预览不调用。颜色使用深色墨 #111827 并乘以档位透明度（浅 25% / 中 45% / 深 65%）；
/// 非平铺位置按 WatermarkLayout 锚点紧贴四角，平铺使用 -30° 斜向重复网格。
/// </summary>
public static class WatermarkRenderer
{
    private static readonly FontFamily WatermarkFontFamily = new("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
    private static readonly Typeface WatermarkTypeface = new(WatermarkFontFamily, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly CultureInfo WatermarkCulture = CultureInfo.GetCultureInfo("zh-CN");

    /// <summary>对输出位图叠加水印；null（未启用/空文字）时原样返回源位图（不复制）。</summary>
    public static BitmapSource Apply(BitmapSource source, WatermarkOptions? options)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (options is null || string.IsNullOrWhiteSpace(options.Text))
        {
            return source;
        }

        int width = source.PixelWidth;
        int height = source.PixelHeight;
        if (width <= 0 || height <= 0)
        {
            return source;
        }

        double fontSize = WatermarkLayout.GetFontSizePx(width, height);
        double margin = WatermarkLayout.GetMarginPx(width, height);
        double alpha = Math.Clamp(WatermarkLayout.GetOpacityFactor(options.Opacity), 0.0, 1.0);
        byte alphaByte = (byte)Math.Round(255 * alpha);
        var ink = new SolidColorBrush(Color.FromArgb(alphaByte, 0x11, 0x18, 0x27));
        ink.Freeze();

        var formatted = new FormattedText(
            options.Text,
            WatermarkCulture,
            FlowDirection.LeftToRight,
            WatermarkTypeface,
            fontSize,
            ink,
            pixelsPerDip: 1.0);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (DrawingContext dc = visual.RenderOpen())
        {
            dc.DrawImage(source, new Rect(0, 0, width, height));

            if (options.Position == WatermarkPosition.Tile)
            {
                double stepX = WatermarkLayout.GetTileStep(formatted.WidthIncludingTrailingWhitespace, fontSize).StepX;
                double stepY = WatermarkLayout.GetTileStep(formatted.WidthIncludingTrailingWhitespace, fontSize).StepY;
                double cx = width / 2.0;
                double cy = height / 2.0;
                double diagonal = Math.Sqrt((double)width * width + (double)height * height);
                dc.PushTransform(new RotateTransform(WatermarkLayout.TileRotationDegrees, cx, cy));
                int row = 0;
                for (double y = cy - diagonal / 2.0 - stepY; y <= cy + diagonal / 2.0 + stepY; y += stepY, row++)
                {
                    double shift = (row % 2 == 0) ? 0 : stepX / 2.0;
                    for (double x = cx - diagonal / 2.0 - stepX + shift; x <= cx + diagonal / 2.0 + stepX; x += stepX)
                    {
                        dc.DrawText(formatted, new Point(x, y));
                    }
                }

                dc.Pop();
            }
            else
            {
                (double x, double y) = WatermarkLayout.GetCornerOrigin(
                    options.Position,
                    width,
                    height,
                    formatted.WidthIncludingTrailingWhitespace,
                    formatted.Height,
                    margin);
                dc.DrawText(formatted, new Point(x, y));
            }
        }

        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        target.Freeze();
        return target;
    }
}
