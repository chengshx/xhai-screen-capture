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

    public const int MosaicBlockPx = 10;

    public static double GetStrokeDip(StrokeWidthTier tier) => tier switch
    {
        StrokeWidthTier.Thin => ThinDip,
        StrokeWidthTier.Medium => MediumDip,
        StrokeWidthTier.Thick => ThickDip,
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "未知线宽档位。"),
    };

    public static double ToPhysical(double dip, double renderScale) => dip * renderScale;
}
