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
    Line,
    Highlighter,
    Counter,
    RegionMosaic,

    /// <summary>v0.14 选择工具：点击选中已有标注，拖动移动，方向键微移，Delete 删除，改色/改线宽/重编辑文字。</summary>
    Select,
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

/// <summary>马赛克笔刷路径；块大小默认 10 物理像素（v0.15 可按设置 6/10/16 或高斯模糊）。</summary>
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

    /// <summary>v0.15 创建时记录的样式；旧标注默认像素化，移动/撤销/改色改宽保持原样。</summary>
    public MosaicStyle Style { get; init; } = MosaicStyle.Pixelate;

    public override ToolKind Tool => ToolKind.Mosaic;
}

/// <summary>
/// 文字标注。Position 为文字排版原点（左上角，带底色时为底色圆角矩形左上角）。
/// v0.16：支持多行（\n）、记录创建时字号 FontSizeDip（18/24/32 DIP，默认 24）与底色 Background（无/白底/黑底）；
/// 之后移动、编辑文字、撤销/重做都保持标注自身记录的样式。
/// </summary>
public sealed record TextAnnotation(PixelPoint Position, string Text) : Annotation
{
    /// <summary>创建时字号（DIP）；旧标注缺省 24 DIP（v0.16 前行为）。</summary>
    public double FontSizeDip { get; init; } = AnnotationMetrics.TextFontDip;

    /// <summary>创建时底色；旧标注缺省无底色。白底=半透明浅色圆角底 + 深色文字，黑底=半透明深色圆角底 + 白色文字。</summary>
    public TextBackground Background { get; init; } = TextBackground.None;

    public override ToolKind Tool => ToolKind.Text;
}


/// <summary>直线标注（拖拽起止点；颜色/线宽规则与矩形/箭头一致）。</summary>
public sealed record LineAnnotation(PixelPoint Start, PixelPoint End) : Annotation
{
    public override ToolKind Tool => ToolKind.Line;
}

/// <summary>高亮笔（荧光笔）：半透明宽笔迹，点集与画笔相同，渲染时使用约 40% 透明度与更粗线宽。</summary>
public sealed record HighlighterAnnotation : Annotation
{
    public HighlighterAnnotation(IEnumerable<PixelPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        Points = points.ToArray();
    }

    public IReadOnlyList<PixelPoint> Points { get; init; }

    public override ToolKind Tool => ToolKind.Highlighter;
}

/// <summary>序号标注：Center 为圆心（全局物理像素），Number 为从 1 递增的序号；大小由 AnnotationMetrics 随 DPI 缩放。</summary>
public sealed record CounterAnnotation(PixelPoint Center, int Number) : Annotation
{
    public override ToolKind Tool => ToolKind.Counter;
}

/// <summary>区域马赛克（v0.8）：矩形整块打码，块大小默认 10 物理像素；v0.15 支持像素化/高斯模糊样式与 6/10/16 大小。</summary>
public sealed record RegionMosaicAnnotation : Annotation
{
    public RegionMosaicAnnotation(PixelPoint start, PixelPoint end, int blockSize = AnnotationMetrics.MosaicBlockPx)
    {
        if (blockSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockSize), "马赛克块大小必须大于 0。");
        }

        Start = start;
        End = end;
        BlockSize = blockSize;
    }

    public PixelPoint Start { get; init; }

    public PixelPoint End { get; init; }

    public int BlockSize { get; init; }

    /// <summary>v0.15 创建时记录的样式；旧标注默认像素化，移动/撤销/改色改宽保持原样。</summary>
    public MosaicStyle Style { get; init; } = MosaicStyle.Pixelate;

    public override ToolKind Tool => ToolKind.RegionMosaic;
}

/// <summary>序号递增规则（纯逻辑，便于测试）：下一个序号 = 当前生效序号标注中的最大序号 + 1；无序号时为 1。</summary>
public static class CounterNumbering
{
    public static int Next(IEnumerable<Annotation> applied)
    {
        ArgumentNullException.ThrowIfNull(applied);
        int max = 0;
        foreach (Annotation annotation in applied)
        {
            if (annotation is CounterAnnotation counter && counter.Number > max)
            {
                max = counter.Number;
            }
        }

        return max + 1;
    }
}
