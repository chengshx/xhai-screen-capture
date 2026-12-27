using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Annotations;

public readonly record struct ArrowShape(
    PixelPoint Start,
    PixelPoint ShaftEnd,
    PixelPoint Tip,
    PixelPoint BaseLeft,
    PixelPoint BaseRight,
    double HeadLength);

/// <summary>箭头几何计算（纯函数，便于单元测试与预览/导出共用）。</summary>
public static class ArrowGeometry
{
    public const double HeadLengthDip = 18.0;
    public const double HeadHalfWidthRatio = 0.42;
    public const double MaxHeadLengthRatio = 0.75;

    /// <summary>
    /// 计算箭头形状。箭头头部长度随线宽增大，但不会超过整条箭头的 75%，
    /// 短箭头会自动缩小箭头头部。
    /// </summary>
    public static ArrowShape? Compute(PixelPoint start, PixelPoint end, double thicknessPx, double renderScale)
    {
        double dx = end.X - start.X;
        double dy = end.Y - start.Y;
        double length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 0.001)
        {
            return null;
        }

        double ux = dx / length;
        double uy = dy / length;
        double px = -uy;
        double py = ux;

        double desiredHead = (HeadLengthDip + thicknessPx * 1.4) * renderScale;
        double headLength = Math.Min(desiredHead, length * MaxHeadLengthRatio);
        double halfWidth = headLength * HeadHalfWidthRatio;

        double baseX = end.X - ux * headLength;
        double baseY = end.Y - uy * headLength;
        double shaftX = end.X - ux * (headLength * 0.85);
        double shaftY = end.Y - uy * (headLength * 0.85);

        return new ArrowShape(
            start,
            RoundPoint(shaftX, shaftY),
            end,
            RoundPoint(baseX + px * halfWidth, baseY + py * halfWidth),
            RoundPoint(baseX - px * halfWidth, baseY - py * halfWidth),
            headLength);
    }

    private static PixelPoint RoundPoint(double x, double y) =>
        new((int)Math.Round(x, MidpointRounding.AwayFromZero), (int)Math.Round(y, MidpointRounding.AwayFromZero));
}
