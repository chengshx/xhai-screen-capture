namespace XhaiScreenCapture.Core.Geometry;

/// <summary>
/// v0.16 固定区域截图规则（纯逻辑）：区域合法性、是否完整落在某个显示器范围内、目标显示器选择。
/// 坐标均为全局物理像素。
/// </summary>
public static class FixedRegionRules
{
    /// <summary>防止异常 JSON 造成荒谬数值的上限（像素）。</summary>
    public const int MaxCoordinateMagnitude = 1_000_000;
    public const int MinSizePx = 8;

    public static bool IsValid(PixelRect region) =>
        region.Width > 0 && region.Height > 0
        && Math.Abs(region.X) <= MaxCoordinateMagnitude && Math.Abs(region.Y) <= MaxCoordinateMagnitude
        && region.Width <= MaxCoordinateMagnitude && region.Height <= MaxCoordinateMagnitude;

    /// <summary>判断固定区域是否完整落在任意一个显示器矩形内（跨屏区域视为越界，需重新框选）。</summary>
    public static bool IsWithinAnyMonitor(PixelRect region, IEnumerable<PixelRect> monitorBounds)
    {
        ArgumentNullException.ThrowIfNull(monitorBounds);
        if (!IsValid(region))
        {
            return false;
        }

        foreach (PixelRect monitor in monitorBounds)
        {
            if (region.Left >= monitor.Left && region.Top >= monitor.Top
                && region.Right <= monitor.Right && region.Bottom <= monitor.Bottom)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>返回完整包含固定区域的显示器；越界返回 null。</summary>
    public static PixelRect? FindContainingMonitor(PixelRect region, IEnumerable<PixelRect> monitorBounds)
    {
        ArgumentNullException.ThrowIfNull(monitorBounds);
        if (!IsValid(region))
        {
            return null;
        }

        foreach (PixelRect monitor in monitorBounds)
        {
            if (region.Left >= monitor.Left && region.Top >= monitor.Top
                && region.Right <= monitor.Right && region.Bottom <= monitor.Bottom)
            {
                return monitor;
            }
        }

        return null;
    }

    public static string Format(PixelRect region) => $"({region.X}, {region.Y}) {region.Width}×{region.Height}";
}
