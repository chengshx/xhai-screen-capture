namespace XhaiScreenCapture.Core.Annotations;

public enum StrokeWidthTier
{
    Thin,
    Medium,
    Thick,
}

/// <summary>
/// 标注尺寸基准（DIP）。实际物理像素宽度 = DIP 基准 × 所在显示器的缩放比例，
/// 这样在 100%/125%/150% 下屏幕上看到的粗细一致，输出图也按物理像素 1:1 渲染。
/// 马赛克块大小固定为约 10 物理像素。
/// </summary>
public static class AnnotationMetrics
{
    public const double ThinDip = 3.0;
    public const double MediumDip = 5.0;
    public const double ThickDip = 8.0;

    public const double MosaicBrushDip = 28.0;
    public const double TextFontDip = 24.0;
    public const double TextShadowOffsetDip = 1.5;

    /// <summary>高亮笔（荧光笔）透明度约 40%，压在文字上仍可读。</summary>
    public const double HighlighterOpacity = 0.40;

    /// <summary>序号圆标尺寸（DIP）：直径 28 DIP，随显示器 DPI 缩放；内部数字字号 15 DIP。</summary>
    public const double CounterRadiusDip = 14.0;
    public const double CounterFontDip = 15.0;
    public const double CounterRingDip = 1.6;
    public const double CounterShadowOffsetDip = 1.0;

    /// <summary>高亮笔比同档位画笔粗一档：细→中(5)、中→粗(8)、粗→12 DIP。</summary>
    public const double HighlighterThickDip = 12.0;

    public const int MosaicBlockPx = 10;

    public static double GetStrokeDip(StrokeWidthTier tier) => tier switch
    {
        StrokeWidthTier.Thin => ThinDip,
        StrokeWidthTier.Medium => MediumDip,
        StrokeWidthTier.Thick => ThickDip,
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "未知线宽档位。"),
    };

    public static double GetHighlighterStrokeDip(StrokeWidthTier tier) => tier switch
    {
        StrokeWidthTier.Thin => MediumDip,
        StrokeWidthTier.Medium => ThickDip,
        StrokeWidthTier.Thick => HighlighterThickDip,
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "未知线宽档位。"),
    };

    public static double ToPhysical(double dip, double renderScale) => dip * renderScale;
}
