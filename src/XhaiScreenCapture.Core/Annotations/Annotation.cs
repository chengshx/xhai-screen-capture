using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Annotations;

public enum ToolKind
{
    Rectangle,
    Ellipse,
    Arrow,
    Pen,
    Mosaic,
    Text,
}

/// <summary>
/// 标注图元基类。坐标全部为全局物理像素，与冻结原图对齐；
/// 因此调整选区时标注仍锚定在原屏幕内容上，最终输出按选区裁剪。
/// </summary>
public abstract record Annotation
{
    public RgbColor Color { get; init; } = RgbColor.Red;

    public StrokeWidthTier Width { get; init; } = StrokeWidthTier.Medium;

    public abstract ToolKind Tool { get; }
}

public sealed record RectangleAnnotation(PixelPoint Start, PixelPoint End) : Annotation
{
    public override ToolKind Tool => ToolKind.Rectangle;
}

public sealed record EllipseAnnotation(PixelPoint Start, PixelPoint End) : Annotation
{
    public override ToolKind Tool => ToolKind.Ellipse;
}

public sealed record ArrowAnnotation(PixelPoint Start, PixelPoint End) : Annotation
{
    public override ToolKind Tool => ToolKind.Arrow;
}

/// <summary>画笔自由曲线。</summary>
public sealed record FreehandAnnotation : Annotation
{
    public FreehandAnnotation(IEnumerable<PixelPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        Points = points.ToArray();
    }

    public IReadOnlyList<PixelPoint> Points { get; init; }

    public override ToolKind Tool => ToolKind.Pen;
}

/// <summary>马赛克笔刷路径；块大小约 8–12 物理像素，默认 10。</summary>
public sealed record MosaicAnnotation : Annotation
{
    public MosaicAnnotation(IEnumerable<PixelPoint> points, int blockSize = AnnotationMetrics.MosaicBlockPx)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (blockSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockSize), "马赛克块大小必须大于 0。");
        }

        Points = points.ToArray();
        BlockSize = blockSize;
    }

    public IReadOnlyList<PixelPoint> Points { get; init; }

    public int BlockSize { get; init; }

    public override ToolKind Tool => ToolKind.Mosaic;
}

/// <summary>文字标注。Position 为文字排版原点（左上角），字号由 AnnotationMetrics.TextFontDip 决定。</summary>
public sealed record TextAnnotation(PixelPoint Position, string Text) : Annotation
{
    public override ToolKind Tool => ToolKind.Text;
}
