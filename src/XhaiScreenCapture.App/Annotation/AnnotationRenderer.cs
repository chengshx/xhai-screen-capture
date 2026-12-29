using System.Collections.Concurrent;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Rendering;

/// <summary>
/// 标注绘制器：预览（覆盖层 OnRender，按显示器缩放后的物理像素变换）与最终导出
/// （输出位图 1:1 物理像素）共用同一套绘制代码，保证位置、线宽、颜色一致。
/// 所有坐标均为全局物理像素；renderScale 为所在显示器缩放比例（1.0 = 96 DPI）。
/// </summary>
public static class AnnotationRenderer
{
    private static readonly FontFamily AnnotationFontFamily = new("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
    private static readonly Typeface TextTypeface = new(AnnotationFontFamily, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly CultureInfo TextCulture = CultureInfo.GetCultureInfo("zh-CN");

    private static readonly Brush ShadowBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0)));
    private static readonly Brush TextShadowBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0)));
    private static readonly ConcurrentDictionary<RgbColor, SolidColorBrush> BrushCache = new();
    private static readonly ConcurrentDictionary<RgbColor, SolidColorBrush> HighlighterBrushCache = new();
    private static readonly Brush DarkCounterTextBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37)));

    private const double ShadowOffsetDip = 1.2;
    private const double ShadowExtraDip = 2.0;

    public static void Draw(
        DrawingContext dc,
        IEnumerable<Annotation> annotations,
        double renderScale,
        Func<int, BitmapSource>? pixelatedBitmapProvider,
        PixelRect sourceBounds,
        Func<MosaicStyle, int, BitmapSource>? mosaicBitmapProvider = null)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(annotations);
        foreach (var annotation in annotations)
        {
            DrawOne(dc, annotation, renderScale, pixelatedBitmapProvider, sourceBounds, mosaicBitmapProvider);
        }
    }

    public static void DrawOne(
        DrawingContext dc,
        Annotation annotation,
        double renderScale,
        Func<int, BitmapSource>? pixelatedBitmapProvider,
        PixelRect sourceBounds,
        Func<MosaicStyle, int, BitmapSource>? mosaicBitmapProvider = null)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(annotation);
        double scale = renderScale > 0 ? renderScale : 1.0;

        switch (annotation)
        {
            case RectangleAnnotation rect:
                DrawRectangle(dc, rect, scale);
                break;
            case EllipseAnnotation ellipse:
                DrawEllipse(dc, ellipse, scale);
                break;
            case ArrowAnnotation arrow:
                DrawArrow(dc, arrow, scale);
                break;
            case FreehandAnnotation freehand:
                DrawFreehand(dc, freehand, scale);
                break;
            case MosaicAnnotation mosaic:
                DrawMosaic(dc, mosaic, scale, pixelatedBitmapProvider, sourceBounds, mosaicBitmapProvider);
                break;
            case TextAnnotation text:
                DrawText(dc, text, scale);
                break;
            case LineAnnotation line:
                DrawLine(dc, line, scale);
                break;
            case HighlighterAnnotation highlighter:
                DrawHighlighter(dc, highlighter, scale);
                break;
            case CounterAnnotation counter:
                DrawCounter(dc, counter, scale);
                break;
            case RegionMosaicAnnotation regionMosaic:
                DrawRegionMosaic(dc, regionMosaic, scale, pixelatedBitmapProvider, sourceBounds, mosaicBitmapProvider);
                break;
        }
    }

    private static void DrawRectangle(DrawingContext dc, RectangleAnnotation annotation, double scale)
    {
        PixelRect r = PixelRect.FromPoints(annotation.Start, annotation.End);
        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        var geometry = BuildPolylineGeometry(
            new[]
            {
                new PixelPoint(r.Left, r.Top),
                new PixelPoint(r.Right, r.Top),
                new PixelPoint(r.Right, r.Bottom),
                new PixelPoint(r.Left, r.Bottom),
            },
            closed: true);

        DrawStrokedGeometry(dc, geometry, annotation.Color, StrokePx(annotation, scale), scale);
    }

    private static void DrawEllipse(DrawingContext dc, EllipseAnnotation annotation, double scale)
    {
        PixelRect r = PixelRect.FromPoints(annotation.Start, annotation.End);
        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        var geometry = new EllipseGeometry(new Rect(r.Left, r.Top, r.Width, r.Height));
        DrawStrokedGeometry(dc, geometry, annotation.Color, StrokePx(annotation, scale), scale);
    }

    private static void DrawArrow(DrawingContext dc, ArrowAnnotation annotation, double scale)
    {
        double thickness = StrokePx(annotation, scale);
        ArrowShape? maybeShape = ArrowGeometry.Compute(annotation.Start, annotation.End, thickness, scale);
        if (maybeShape is not ArrowShape shape)
        {
            return;
        }

        double offset = ShadowOffsetDip * scale;
        var start = ToPoint(shape.Start);
        var shaftEnd = ToPoint(shape.ShaftEnd);
        Geometry head = BuildTriangle(shape.Tip, shape.BaseLeft, shape.BaseRight);

        // 阴影
        dc.PushTransform(new TranslateTransform(0, offset));
        dc.DrawLine(CreatePen(ShadowBrush, thickness + ShadowExtraDip * scale), start, shaftEnd);
        dc.DrawGeometry(ShadowBrush, null, head);
        dc.Pop();

        // 箭杆 + 箭头
        dc.DrawLine(CreatePen(GetBrush(annotation.Color), thickness), start, shaftEnd);
        dc.DrawGeometry(GetBrush(annotation.Color), null, head);
    }

    private static void DrawFreehand(DrawingContext dc, FreehandAnnotation annotation, double scale)
    {
        var points = annotation.Points;
        if (points.Count == 0)
        {
            return;
        }

        double thickness = StrokePx(annotation, scale);
        double radius = thickness / 2.0;
        double offset = ShadowOffsetDip * scale;

        if (points.Count == 1)
        {
            var center = ToPoint(points[0]);
            dc.DrawEllipse(ShadowBrush, null, new Point(center.X, center.Y + offset), radius + scale, radius + scale);
            dc.DrawEllipse(GetBrush(annotation.Color), null, center, radius, radius);
            return;
        }

        var geometry = BuildPolylineGeometry(points, closed: false);
        DrawStrokedGeometry(dc, geometry, annotation.Color, thickness, scale);
    }


    private static void DrawLine(DrawingContext dc, LineAnnotation annotation, double scale)
    {
        if (annotation.Start == annotation.End)
        {
            return;
        }

        double thickness = StrokePx(annotation, scale);
        var geometry = BuildPolylineGeometry(new[] { annotation.Start, annotation.End }, closed: false);
        DrawStrokedGeometry(dc, geometry, annotation.Color, thickness, scale);
    }

    private static void DrawHighlighter(DrawingContext dc, HighlighterAnnotation annotation, double scale)
    {
        var points = annotation.Points;
        if (points.Count == 0)
        {
            return;
        }

        double thickness = AnnotationMetrics.ToPhysical(AnnotationMetrics.GetHighlighterStrokeDip(annotation.Width), scale);
        double radius = thickness / 2.0;
        Brush brush = GetHighlighterBrush(annotation.Color);
        var pen = new Pen(brush, Math.Max(1.5, thickness))
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();

        if (points.Count == 1)
        {
            dc.DrawEllipse(brush, null, ToPoint(points[0]), radius, radius);
            return;
        }

        var geometry = BuildPolylineGeometry(points, closed: false);
        dc.DrawGeometry(null, pen, geometry);
    }

    private static void DrawCounter(DrawingContext dc, CounterAnnotation annotation, double scale)
    {
        double radius = AnnotationMetrics.CounterRadiusDip * scale;
        if (radius <= 0.5)
        {
            return;
        }

        var center = ToPoint(annotation.Center);
        double offset = AnnotationMetrics.CounterShadowOffsetDip * scale;
        double ringWidth = Math.Max(1.0, AnnotationMetrics.CounterRingDip * scale);

        dc.DrawEllipse(ShadowBrush, null, new Point(center.X, center.Y + offset), radius + 0.5 * scale, radius + 0.5 * scale);
        dc.DrawEllipse(GetBrush(annotation.Color), new Pen(Brushes.White, ringWidth), center, radius, radius);

        string text = annotation.Number.ToString(CultureInfo.InvariantCulture);
        double fontSize = AnnotationMetrics.CounterFontDip * scale;
        Brush textBrush = IsLightColor(annotation.Color) ? DarkCounterTextBrush : Brushes.White;
        var formatted = new FormattedText(text, TextCulture, FlowDirection.LeftToRight, TextTypeface, fontSize, textBrush, pixelsPerDip: 1.0);
        double maxTextWidth = radius * 1.65;
        if (formatted.Width > maxTextWidth && formatted.Width > 0)
        {
            fontSize = Math.Max(4.0, fontSize * maxTextWidth / formatted.Width);
            formatted = new FormattedText(text, TextCulture, FlowDirection.LeftToRight, TextTypeface, fontSize, textBrush, pixelsPerDip: 1.0);
        }

        var origin = new Point(center.X - formatted.Width / 2.0, center.Y - formatted.Height / 2.0);
        dc.DrawText(formatted, origin);
    }

    private static void DrawRegionMosaic(
        DrawingContext dc,
        RegionMosaicAnnotation annotation,
        double scale,
        Func<int, BitmapSource>? pixelatedBitmapProvider,
        PixelRect sourceBounds,
        Func<MosaicStyle, int, BitmapSource>? mosaicBitmapProvider)
    {
        _ = scale;
        PixelRect r = PixelRect.FromPoints(annotation.Start, annotation.End);
        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        BitmapSource? pixelated = ResolveMosaicBitmap(annotation.Style, annotation.BlockSize, pixelatedBitmapProvider, mosaicBitmapProvider);
        if (pixelated is null)
        {
            return;
        }

        Brush mosaicBrush = CreateMosaicBrush(pixelated, sourceBounds);
        dc.DrawRectangle(mosaicBrush, null, new Rect(r.Left, r.Top, r.Width, r.Height));
    }

    private static bool IsLightColor(RgbColor color)
    {
        int luminance = (color.R * 299 + color.G * 587 + color.B * 114) / 1000;
        return luminance >= 170;
    }

    private static SolidColorBrush GetHighlighterBrush(RgbColor color) =>
        HighlighterBrushCache.GetOrAdd(color, static c =>
        {
            byte alpha = (byte)Math.Round(255 * AnnotationMetrics.HighlighterOpacity);
            var brush = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
            brush.Freeze();
            return brush;
        });

    private static void DrawMosaic(
        DrawingContext dc,
        MosaicAnnotation annotation,
        double scale,
        Func<int, BitmapSource>? pixelatedBitmapProvider,
        PixelRect sourceBounds,
        Func<MosaicStyle, int, BitmapSource>? mosaicBitmapProvider)
    {
        var points = annotation.Points;
        if (points.Count == 0)
        {
            return;
        }

        BitmapSource? pixelated = ResolveMosaicBitmap(annotation.Style, annotation.BlockSize, pixelatedBitmapProvider, mosaicBitmapProvider);
        if (pixelated is null)
        {
            return;
        }

        Brush mosaicBrush = CreateMosaicBrush(pixelated, sourceBounds);
        double brushWidth = AnnotationMetrics.MosaicBrushDip * scale;
        double radius = brushWidth / 2.0;

        if (points.Count == 1)
        {
            var center = ToPoint(points[0]);
            dc.DrawEllipse(mosaicBrush, null, center, radius, radius);
            return;
        }

        var geometry = BuildPolylineGeometry(points, closed: false);
        var pen = new Pen(mosaicBrush, Math.Max(0.5, brushWidth))
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }

    private static readonly Brush TextWhiteBackgroundBrush = Freeze(new SolidColorBrush(Color.FromArgb(0xDB, 0xFF, 0xFF, 0xFF)));
    private static readonly Brush TextBlackBackgroundBrush = Freeze(new SolidColorBrush(Color.FromArgb(0xB8, 0x11, 0x18, 0x27)));
    private static readonly Brush TextDarkInkBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27)));

    /// <summary>
    /// v0.16：多行文字（按 \n 分行，行高 = 字号 × 1.35）、创建时字号（DIP × 渲染比例）、
    /// 可选半透明圆角底色（白底深字 / 黑底白字，带 10×6 DIP 内边距与 6 DIP 圆角）；无底色沿用文字颜色 + 阴影。
    /// 预览与导出共用，因此 1:1 导出与覆盖层显示一致。
    /// </summary>
    private static void DrawText(DrawingContext dc, TextAnnotation annotation, double scale)
    {
        if (string.IsNullOrEmpty(annotation.Text))
        {
            return;
        }

        IReadOnlyList<string> lines = TextStyles.SplitLines(annotation.Text);
        if (lines.Count == 0)
        {
            return;
        }

        double fontSize = TextStyles.NormalizeFontDip(annotation.FontSizeDip) * scale;
        double lineHeight = fontSize * TextStyles.LineHeightFactor;
        bool hasBackground = annotation.Background != TextBackground.None;
        Brush textBrush = annotation.Background switch
        {
            TextBackground.White => TextDarkInkBrush,
            TextBackground.Black => Brushes.White,
            _ => GetBrush(annotation.Color),
        };

        var formatted = new FormattedText[lines.Count];
        double maxWidth = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];
            formatted[i] = new FormattedText(
                line.Length == 0 ? " " : line,
                TextCulture,
                FlowDirection.LeftToRight,
                TextTypeface,
                fontSize,
                textBrush,
                pixelsPerDip: 1.0);
            if (line.Length > 0)
            {
                maxWidth = Math.Max(maxWidth, formatted[i].WidthIncludingTrailingWhitespace);
            }
            else
            {
                formatted[i] = new FormattedText(string.Empty, TextCulture, FlowDirection.LeftToRight, TextTypeface, fontSize, textBrush, pixelsPerDip: 1.0);
            }
        }

        double originX = annotation.Position.X;
        double originY = annotation.Position.Y;
        if (hasBackground)
        {
            double padX = TextStyles.BackgroundPaddingHorizontalDip * scale;
            double padY = TextStyles.BackgroundPaddingVerticalDip * scale;
            double radius = TextStyles.BackgroundCornerRadiusDip * scale;
            var backgroundRect = new Rect(
                originX,
                originY,
                Math.Max(1, maxWidth + padX * 2),
                Math.Max(1, lineHeight * lines.Count + padY * 2));
            Brush backgroundBrush = annotation.Background == TextBackground.White ? TextWhiteBackgroundBrush : TextBlackBackgroundBrush;
            dc.DrawRoundedRectangle(backgroundBrush, null, backgroundRect, radius, radius);
            originX += padX;
            originY += padY;
        }

        double offset = AnnotationMetrics.TextShadowOffsetDip * scale;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Length == 0)
            {
                continue;
            }

            double y = originY + i * lineHeight;
            if (!hasBackground)
            {
                var shadow = new FormattedText(lines[i], TextCulture, FlowDirection.LeftToRight, TextTypeface, fontSize, TextShadowBrush, pixelsPerDip: 1.0);
                dc.DrawText(shadow, new Point(originX, y + offset));
            }

            dc.DrawText(formatted[i], new Point(originX, y));
        }
    }

    private static void DrawStrokedGeometry(DrawingContext dc, Geometry geometry, RgbColor color, double thicknessPx, double scale)
    {
        double offset = ShadowOffsetDip * scale;
        dc.PushTransform(new TranslateTransform(0, offset));
        dc.DrawGeometry(null, CreatePen(ShadowBrush, thicknessPx + ShadowExtraDip * scale), geometry);
        dc.Pop();

        dc.DrawGeometry(null, CreatePen(GetBrush(color), thicknessPx), geometry);
    }

    private static double StrokePx(Annotation annotation, double scale) =>
        AnnotationMetrics.ToPhysical(AnnotationMetrics.GetStrokeDip(annotation.Width), scale);

    private static Pen CreatePen(Brush brush, double thicknessPx)
    {
        var pen = new Pen(brush, Math.Max(0.5, thicknessPx))
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();
        return pen;
    }

    private static Geometry BuildPolylineGeometry(IReadOnlyList<PixelPoint> points, bool closed)
    {
        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(ToPoint(points[0]), isFilled: false, isClosed: closed);
            for (int i = 1; i < points.Count; i++)
            {
                ctx.LineTo(ToPoint(points[i]), isStroked: true, isSmoothJoin: false);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private static Geometry BuildTriangle(PixelPoint a, PixelPoint b, PixelPoint c)
    {
        var geometry = new StreamGeometry();
        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(ToPoint(a), isFilled: true, isClosed: true);
            ctx.LineTo(ToPoint(b), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(ToPoint(c), isStroked: false, isSmoothJoin: false);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>
    /// 解析马赛克位图：v0.15 起优先使用样式感知 provider；旧调用只提供 pixelatedBitmapProvider 时仅支持像素化（高斯模糊无法渲染则不绘制）。
    /// </summary>
    private static BitmapSource? ResolveMosaicBitmap(
        MosaicStyle style,
        int blockSize,
        Func<int, BitmapSource>? pixelatedBitmapProvider,
        Func<MosaicStyle, int, BitmapSource>? mosaicBitmapProvider)
    {
        if (mosaicBitmapProvider is not null)
        {
            return mosaicBitmapProvider(style, blockSize);
        }

        return style == MosaicStyle.Pixelate ? pixelatedBitmapProvider?.Invoke(blockSize) : null;
    }

    /// <summary>
    /// 用像素化位图作为画刷：Viewport 对齐冻结原图在全局物理坐标系中的位置，
    /// 再用圆头笔刷沿路径描边，即可在任意形状内显示像素化内容。
    /// </summary>
    private static Brush CreateMosaicBrush(BitmapSource pixelated, PixelRect sourceBounds)
    {
        var brush = new ImageBrush(pixelated)
        {
            Stretch = Stretch.Fill,
            AlignmentX = AlignmentX.Left,
            AlignmentY = AlignmentY.Top,
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, pixelated.PixelWidth, pixelated.PixelHeight),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(sourceBounds.X, sourceBounds.Y, sourceBounds.Width, sourceBounds.Height),
            TileMode = TileMode.None,
        };
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush GetBrush(RgbColor color) =>
        BrushCache.GetOrAdd(color, static c =>
        {
            var brush = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
            brush.Freeze();
            return brush;
        });

    private static Point ToPoint(PixelPoint p) => new(p.X, p.Y);

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
