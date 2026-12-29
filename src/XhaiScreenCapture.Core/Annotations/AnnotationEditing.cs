using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Annotations;

/// <summary>
/// v0.14 标注编辑纯逻辑：选择工具命中测试、选中/移动/改色/改线宽/更新文字等。
/// 所有坐标均为全局物理像素；renderScale 为所在显示器缩放比例（1.0 = 96 DPI），
/// 使命中容差与选框范围随 DPI 正确缩放。支持全部 10 种标注类型（区域马赛克平移后像素化区域随之移动）。
/// </summary>
public static class AnnotationEditing
{
    /// <summary>命中测试的基础容差（DIP）。</summary>
    public const double HitToleranceDip = 5.0;

    /// <summary>平移标注（所有坐标字段同时平移；颜色/线宽/文字/序号/块大小保持不变）。</summary>
    public static Annotation Translate(Annotation annotation, int dx, int dy)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        if (dx == 0 && dy == 0)
        {
            return annotation;
        }

        return annotation switch
        {
            RectangleAnnotation rect => rect with { Start = Offset(rect.Start, dx, dy), End = Offset(rect.End, dx, dy) },
            EllipseAnnotation ellipse => ellipse with { Start = Offset(ellipse.Start, dx, dy), End = Offset(ellipse.End, dx, dy) },
            ArrowAnnotation arrow => arrow with { Start = Offset(arrow.Start, dx, dy), End = Offset(arrow.End, dx, dy) },
            LineAnnotation line => line with { Start = Offset(line.Start, dx, dy), End = Offset(line.End, dx, dy) },
            FreehandAnnotation freehand => freehand with { Points = OffsetPoints(freehand.Points, dx, dy) },
            MosaicAnnotation mosaic => mosaic with { Points = OffsetPoints(mosaic.Points, dx, dy) },
            HighlighterAnnotation highlighter => highlighter with { Points = OffsetPoints(highlighter.Points, dx, dy) },
            TextAnnotation text => text with { Position = Offset(text.Position, dx, dy) },
            CounterAnnotation counter => counter with { Center = Offset(counter.Center, dx, dy) },
            RegionMosaicAnnotation region => region with { Start = Offset(region.Start, dx, dy), End = Offset(region.End, dx, dy) },
            _ => throw new ArgumentException($"未知标注类型：{annotation.GetType().Name}", nameof(annotation)),
        };
    }

    /// <summary>修改标注颜色（对马赛克/区域马赛克像素化效果无视觉变化，但保留属性以统一编辑语义）。</summary>
    public static Annotation Recolor(Annotation annotation, RgbColor color)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        return annotation with { Color = color };
    }

    /// <summary>修改标注线宽档位（文字/序号/马赛克等按各自渲染规则使用或忽略）。</summary>
    public static Annotation Restyle(Annotation annotation, StrokeWidthTier width)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        return annotation with { Width = width };
    }

    /// <summary>更新文字标注文本（保留位置、颜色、线宽）。</summary>
    public static TextAnnotation WithText(TextAnnotation annotation, string text)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        ArgumentNullException.ThrowIfNull(text);
        return annotation with { Text = text };
    }

    /// <summary>计算标注的全局物理像素外接框（包含线宽/笔刷半径与少量选择内边距），用于选中高亮选框。</summary>
    public static PixelRect GetBounds(Annotation annotation, double renderScale)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        double scale = renderScale > 0 ? renderScale : 1.0;
        int tol = Px(HitToleranceDip * scale);

        switch (annotation)
        {
            case RectangleAnnotation rect:
                return Inflate(rect.Start, rect.End, StrokePad(rect, scale) + tol);
            case EllipseAnnotation ellipse:
                return Inflate(ellipse.Start, ellipse.End, StrokePad(ellipse, scale) + tol);
            case ArrowAnnotation arrow:
                return Inflate(arrow.Start, arrow.End, StrokePad(arrow, scale) + tol + Px(4 * scale));
            case LineAnnotation line:
                return Inflate(line.Start, line.End, StrokePad(line, scale) + tol);
            case FreehandAnnotation freehand:
                return InflatePoints(freehand.Points, StrokePad(freehand, scale) + tol);
            case MosaicAnnotation mosaic:
                return InflatePoints(mosaic.Points, Px(AnnotationMetrics.MosaicBrushDip / 2.0 * scale) + tol);
            case HighlighterAnnotation highlighter:
                return InflatePoints(highlighter.Points, HighlighterPad(highlighter, scale) + tol);
            case TextAnnotation text:
                return TextBounds(text, scale, tol);
            case CounterAnnotation counter:
                int radius = Px(AnnotationMetrics.CounterRadiusDip * scale) + Px(AnnotationMetrics.CounterRingDip * scale) + tol;
                return PixelRect.FromLtrb(counter.Center.X - radius, counter.Center.Y - radius, counter.Center.X + radius, counter.Center.Y + radius);
            case RegionMosaicAnnotation region:
                return Inflate(region.Start, region.End, tol);
            default:
                throw new ArgumentException($"未知标注类型：{annotation.GetType().Name}", nameof(annotation));
        }
    }

    /// <summary>返回最上层命中的标注索引（从最后绘制的标注向前查找）；未命中返回 -1。</summary>
    public static int HitTest(IReadOnlyList<Annotation> annotations, PixelPoint point, double renderScale)
    {
        ArgumentNullException.ThrowIfNull(annotations);
        for (int i = annotations.Count - 1; i >= 0; i--)
        {
            if (HitTestAnnotation(annotations[i], point, renderScale))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>判断点是否命中单个标注（含容差；矩形/椭圆/区域马赛克点击内部也命中）。</summary>
    public static bool HitTestAnnotation(Annotation annotation, PixelPoint point, double renderScale)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        double scale = renderScale > 0 ? renderScale : 1.0;
        double tol = HitToleranceDip * scale;

        switch (annotation)
        {
            case RectangleAnnotation rect:
            {
                PixelRect r = PixelRect.FromPoints(rect.Start, rect.End);
                return ContainsExpanded(r, point, tol + StrokePad(rect, scale));
            }

            case EllipseAnnotation ellipse:
            {
                PixelRect r = PixelRect.FromPoints(ellipse.Start, ellipse.End);
                double cx = r.X + r.Width / 2.0;
                double cy = r.Y + r.Height / 2.0;
                double rx = r.Width / 2.0 + tol + StrokePad(ellipse, scale);
                double ry = r.Height / 2.0 + tol + StrokePad(ellipse, scale);
                if (rx <= 0 || ry <= 0)
                {
                    return false;
                }

                double dx = (point.X - cx) / rx;
                double dy = (point.Y - cy) / ry;
                return dx * dx + dy * dy <= 1.0;
            }

            case ArrowAnnotation arrow:
                return DistanceToSegment(point, arrow.Start, arrow.End) <= tol + StrokePad(arrow, scale) + 2 * scale;

            case LineAnnotation line:
                return DistanceToSegment(point, line.Start, line.End) <= tol + StrokePad(line, scale);

            case FreehandAnnotation freehand:
                return DistanceToPoints(freehand.Points, point) <= tol + StrokePad(freehand, scale);

            case MosaicAnnotation mosaic:
                return DistanceToPoints(mosaic.Points, point) <= tol + AnnotationMetrics.MosaicBrushDip / 2.0 * scale;

            case HighlighterAnnotation highlighter:
                return DistanceToPoints(highlighter.Points, point) <= tol + HighlighterPad(highlighter, scale);

            case TextAnnotation text:
            {
                PixelRect b = TextBounds(text, scale, Px(tol));
                return ContainsExpanded(b, point, 0);
            }

            case CounterAnnotation counter:
            {
                double radius = (AnnotationMetrics.CounterRadiusDip + AnnotationMetrics.CounterRingDip) * scale + tol;
                double dx = point.X - counter.Center.X;
                double dy = point.Y - counter.Center.Y;
                return dx * dx + dy * dy <= radius * radius;
            }

            case RegionMosaicAnnotation region:
            {
                PixelRect r = PixelRect.FromPoints(region.Start, region.End);
                return ContainsExpanded(r, point, tol);
            }

            default:
                return false;
        }
    }

    private static PixelPoint Offset(PixelPoint point, int dx, int dy) => new(point.X + dx, point.Y + dy);

    private static PixelPoint[] OffsetPoints(IReadOnlyList<PixelPoint> points, int dx, int dy)
    {
        var result = new PixelPoint[points.Count];
        for (int i = 0; i < points.Count; i++)
        {
            result[i] = Offset(points[i], dx, dy);
        }

        return result;
    }

    private static int Px(double value) => (int)Math.Ceiling(Math.Max(0, value));

    private static int StrokePad(Annotation annotation, double scale)
    {
        double strokeDip = annotation is HighlighterAnnotation
            ? AnnotationMetrics.GetHighlighterStrokeDip(annotation.Width)
            : AnnotationMetrics.GetStrokeDip(annotation.Width);
        return Px(strokeDip * scale / 2.0) + Px(2 * scale);
    }

    private static int HighlighterPad(HighlighterAnnotation annotation, double scale) =>
        Px(AnnotationMetrics.GetHighlighterStrokeDip(annotation.Width) * scale / 2.0) + Px(2 * scale);

    private static PixelRect Inflate(PixelPoint a, PixelPoint b, int pad)
    {
        PixelRect r = PixelRect.FromPoints(a, b);
        return PixelRect.FromLtrb(r.Left - pad, r.Top - pad, r.Right + pad, r.Bottom + pad);
    }

    private static PixelRect InflatePoints(IReadOnlyList<PixelPoint> points, int pad)
    {
        if (points.Count == 0)
        {
            return default;
        }

        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (PixelPoint p in points)
        {
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
        }

        return PixelRect.FromLtrb(minX - pad, minY - pad, maxX + pad, maxY + pad);
    }

    private static PixelRect TextBounds(TextAnnotation text, double scale, int extraPad)
    {
        double fontSizeDip = TextStyles.NormalizeFontDip(text.FontSizeDip);
        double fontSize = fontSizeDip * scale;
        IReadOnlyList<string> lines = TextStyles.SplitLines(text.Text);
        if (lines.Count == 0)
        {
            lines = new[] { string.Empty };
        }

        double maxWidth = 0;
        foreach (string line in lines)
        {
            maxWidth = Math.Max(maxWidth, MeasureTextLineWidth(line, fontSize));
        }

        double height = fontSize * TextStyles.LineHeightFactor * lines.Count;
        int padX = 0;
        int padY = 0;
        if (text.Background != TextBackground.None)
        {
            padX = Px(TextStyles.BackgroundPaddingHorizontalDip * scale);
            padY = Px(TextStyles.BackgroundPaddingVerticalDip * scale);
        }

        int pad = Px(4 * scale) + extraPad;
        return PixelRect.FromLtrb(
            text.Position.X - padX - pad,
            text.Position.Y - padY - pad,
            text.Position.X + Px(maxWidth) + padX + pad,
            text.Position.Y + Px(height) + padY + pad);
    }

    /// <summary>单行文字宽度估算（供选框/命中区域使用；按全角 1.0、西文 0.62、空白 0.35 倍字号估算）。</summary>
    public static double MeasureTextLineWidth(string? line, double fontSizePx)
    {
        double width = 0;
        if (string.IsNullOrEmpty(line) || fontSizePx <= 0)
        {
            return width;
        }

        foreach (char c in line)
        {
            if (c == '\r' || c == '\n')
            {
                continue;
            }

            if (c == ' ' || c == '\t')
            {
                width += fontSizePx * 0.35;
            }
            else if (c > 0x2E7F)
            {
                width += fontSizePx;
            }
            else
            {
                width += fontSizePx * 0.62;
            }
        }

        return width;
    }

    private static bool ContainsExpanded(PixelRect rect, PixelPoint point, double pad)
    {
        return point.X >= rect.Left - pad && point.X <= rect.Right + pad
            && point.Y >= rect.Top - pad && point.Y <= rect.Bottom + pad;
    }

    private static double DistanceToPoints(IReadOnlyList<PixelPoint> points, PixelPoint p)
    {
        if (points.Count == 0)
        {
            return double.PositiveInfinity;
        }

        if (points.Count == 1)
        {
            return Distance(points[0], p);
        }

        double best = double.PositiveInfinity;
        for (int i = 1; i < points.Count; i++)
        {
            double d = DistanceToSegment(p, points[i - 1], points[i]);
            if (d < best)
            {
                best = d;
            }
        }

        return best;
    }

    private static double Distance(PixelPoint a, PixelPoint b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double DistanceToSegment(PixelPoint p, PixelPoint a, PixelPoint b)
    {
        double vx = b.X - a.X;
        double vy = b.Y - a.Y;
        double lengthSquared = vx * vx + vy * vy;
        if (lengthSquared <= 0.0001)
        {
            return Distance(p, a);
        }

        double t = ((p.X - a.X) * vx + (p.Y - a.Y) * vy) / lengthSquared;
        t = Math.Clamp(t, 0.0, 1.0);
        double px = a.X + t * vx;
        double py = a.Y + t * vy;
        double dx = p.X - px;
        double dy = p.Y - py;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
