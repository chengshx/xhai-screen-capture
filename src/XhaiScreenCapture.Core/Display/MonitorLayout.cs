using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Display;

/// <summary>
/// 多显示器布局的坐标换算。全局坐标统一为物理像素；局部坐标为相对某个显示器左上角的物理像素。
/// </summary>
public sealed class MonitorLayout
{
    public MonitorLayout(IEnumerable<MonitorInfo> monitors)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        var list = monitors.ToList();
        if (list.Count == 0)
        {
            throw new ArgumentException("至少需要一个显示器。", nameof(monitors));
        }

        Monitors = list;
    }

    public IReadOnlyList<MonitorInfo> Monitors { get; }

    public int Count => Monitors.Count;

    /// <summary>查找包含指定点的显示器；若点落在显示器间隙中则取距离最近的显示器。</summary>
    public int FindMonitorIndex(PixelPoint globalPoint)
    {
        for (int i = 0; i < Monitors.Count; i++)
        {
            if (Monitors[i].Bounds.Contains(globalPoint))
            {
                return i;
            }
        }

        int bestIndex = 0;
        double bestDistance = double.MaxValue;
        for (int i = 0; i < Monitors.Count; i++)
        {
            double distance = DistanceSquaredToRect(globalPoint, Monitors[i].Bounds);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    public MonitorInfo FindMonitor(PixelPoint globalPoint) => Monitors[FindMonitorIndex(globalPoint)];

    public static PixelRect ToLocal(MonitorInfo monitor, PixelRect globalRect) =>
        new(globalRect.X - monitor.Bounds.X, globalRect.Y - monitor.Bounds.Y, globalRect.Width, globalRect.Height);

    public static PixelRect ToGlobal(MonitorInfo monitor, PixelRect localRect) =>
        new(localRect.X + monitor.Bounds.X, localRect.Y + monitor.Bounds.Y, localRect.Width, localRect.Height);

    public static PixelPoint ToLocal(MonitorInfo monitor, PixelPoint globalPoint) =>
        new(globalPoint.X - monitor.Bounds.X, globalPoint.Y - monitor.Bounds.Y);

    public static PixelPoint ToGlobal(MonitorInfo monitor, PixelPoint localPoint) =>
        new(localPoint.X + monitor.Bounds.X, localPoint.Y + monitor.Bounds.Y);

    /// <summary>全局物理像素点 → 覆盖窗口内的 DIP 坐标（按所在显示器 DPI 换算）。</summary>
    public static DipPoint ToDip(MonitorInfo monitor, PixelPoint globalPoint) =>
        new(
            (globalPoint.X - monitor.Bounds.X) / monitor.ScaleX,
            (globalPoint.Y - monitor.Bounds.Y) / monitor.ScaleY);

    /// <summary>物理像素尺寸 → 所在显示器上的 DIP 尺寸。</summary>
    public static DipPoint ToDipSize(MonitorInfo monitor, int widthPixels, int heightPixels) =>
        new(widthPixels / monitor.ScaleX, heightPixels / monitor.ScaleY);

    /// <summary>把矩形裁剪到显示器范围内（用于窗口高亮、选区限制等）。</summary>
    public static PixelRect ClampToMonitor(MonitorInfo monitor, PixelRect globalRect) =>
        globalRect.Intersect(monitor.Bounds);

    /// <summary>把物理像素点夹到显示器闭区间 [Left, Right] × [Top, Bottom]。</summary>
    public static PixelPoint ClampPointInclusive(MonitorInfo monitor, PixelPoint point) =>
        new(
            Math.Clamp(point.X, monitor.Bounds.Left, monitor.Bounds.Right),
            Math.Clamp(point.Y, monitor.Bounds.Top, monitor.Bounds.Bottom));

    /// <summary>把物理像素点夹到显示器半开区间 [Left, Right) × [Top, Bottom)。</summary>
    public static PixelPoint ClampPointExclusive(MonitorInfo monitor, PixelPoint point)
    {
        var b = monitor.Bounds;
        return new PixelPoint(
            Math.Clamp(point.X, b.Left, Math.Max(b.Left, b.Right - 1)),
            Math.Clamp(point.Y, b.Top, Math.Max(b.Top, b.Bottom - 1)));
    }

    private static double DistanceSquaredToRect(PixelPoint point, PixelRect rect)
    {
        double dx = point.X < rect.Left ? rect.Left - point.X : point.X > rect.Right ? point.X - rect.Right : 0;
        double dy = point.Y < rect.Top ? rect.Top - point.Y : point.Y > rect.Bottom ? point.Y - rect.Bottom : 0;
        return dx * dx + dy * dy;
    }
}
