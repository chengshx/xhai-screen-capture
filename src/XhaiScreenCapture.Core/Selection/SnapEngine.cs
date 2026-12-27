using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Selection;

public enum SnapTargetKind
{
    MonitorEdge,
    WindowEdge,
}

/// <summary>一条吸附候选线：Coordinate 为全局物理像素 X 或 Y 坐标。</summary>
public readonly record struct SnapTarget(SnapTargetKind Kind, int Coordinate);

/// <summary>一次吸附的视觉反馈信息。Axis：0 = 垂直参考线（X 坐标），1 = 水平参考线（Y 坐标）。</summary>
public readonly record struct SnapGuide(int Axis, int Coordinate, SnapTargetKind Kind, int Distance);

/// <summary>框选拖拽吸附结果：移动角点吸附后的位置，以及 X/Y 方向命中的吸附线。</summary>
public readonly record struct SnapOutcome(PixelPoint Point, SnapGuide? X, SnapGuide? Y)
{
    public bool HasSnap => X is not null || Y is not null;
}

/// <summary>手柄缩放吸附结果。</summary>
public readonly record struct ResizeSnapOutcome(PixelRect Rect, SnapGuide? X, SnapGuide? Y)
{
    public bool HasSnap => X is not null || Y is not null;
}

/// <summary>
/// 当前显示器内的吸附候选集合（全局物理像素坐标）。包含显示器四条边界，以及每个可见顶层窗口
/// DWM 边框裁剪到当前显示器后的四条边；重复坐标合并，公共边界优先标记为 MonitorEdge。
/// </summary>
public sealed class SnapTargetSet
{
    private SnapTargetSet(IReadOnlyList<SnapTarget> xTargets, IReadOnlyList<SnapTarget> yTargets)
    {
        XTargets = xTargets;
        YTargets = yTargets;
    }

    public IReadOnlyList<SnapTarget> XTargets { get; }

    public IReadOnlyList<SnapTarget> YTargets { get; }

    public static SnapTargetSet Build(PixelRect monitorBounds, IEnumerable<PixelRect>? windowRects)
    {
        if (monitorBounds.IsEmpty)
        {
            throw new ArgumentException("显示器范围不能为空。", nameof(monitorBounds));
        }

        var xMap = new Dictionary<int, SnapTargetKind>
        {
            [monitorBounds.Left] = SnapTargetKind.MonitorEdge,
            [monitorBounds.Right] = SnapTargetKind.MonitorEdge,
        };
        var yMap = new Dictionary<int, SnapTargetKind>
        {
            [monitorBounds.Top] = SnapTargetKind.MonitorEdge,
            [monitorBounds.Bottom] = SnapTargetKind.MonitorEdge,
        };

        if (windowRects is not null)
        {
            foreach (PixelRect window in windowRects)
            {
                PixelRect clipped = window.Intersect(monitorBounds);
                if (clipped.IsEmpty)
                {
                    continue;
                }

                Merge(xMap, clipped.Left, SnapTargetKind.WindowEdge);
                Merge(xMap, clipped.Right, SnapTargetKind.WindowEdge);
                Merge(yMap, clipped.Top, SnapTargetKind.WindowEdge);
                Merge(yMap, clipped.Bottom, SnapTargetKind.WindowEdge);
            }
        }

        return new SnapTargetSet(ToSortedList(xMap), ToSortedList(yMap));
    }

    private static void Merge(Dictionary<int, SnapTargetKind> map, int coordinate, SnapTargetKind kind)
    {
        if (!map.TryGetValue(coordinate, out SnapTargetKind existing) || (existing == SnapTargetKind.WindowEdge && kind == SnapTargetKind.MonitorEdge))
        {
            map[coordinate] = kind;
        }
    }

    private static IReadOnlyList<SnapTarget> ToSortedList(Dictionary<int, SnapTargetKind> map) =>
        map.OrderBy(kv => kv.Key).Select(kv => new SnapTarget(kv.Value, kv.Key)).ToArray();
}

/// <summary>
/// 选区吸附纯算法（全局物理像素）。阈值以物理像素为单位，按所在显示器 DPI 无需换算。
/// 拖拽框选时吸附移动角点所在的横/纵边；手柄调整时吸附被拖动的边；对边保持不动并保留最小尺寸。
/// 按住 Alt（bypass）或设置关闭（enabled=false）时完全跳过吸附。
/// </summary>
public static class SnapEngine
{
    public const int DefaultThresholdPx = 8;

    public static bool IsActive(bool enabled, bool bypass, int thresholdPx) => enabled && !bypass && thresholdPx > 0;

    public static SnapOutcome SnapDragCorner(
        PixelPoint anchor,
        PixelPoint current,
        PixelRect monitorBounds,
        SnapTargetSet targets,
        int thresholdPx = DefaultThresholdPx,
        bool enabled = true,
        bool bypass = false)
    {
        ArgumentNullException.ThrowIfNull(targets);

        var clamped = new PixelPoint(
            Math.Clamp(current.X, monitorBounds.Left, monitorBounds.Right),
            Math.Clamp(current.Y, monitorBounds.Top, monitorBounds.Bottom));

        if (monitorBounds.IsEmpty || !IsActive(enabled, bypass, thresholdPx))
        {
            return new SnapOutcome(clamped, null, null);
        }

        int x = clamped.X;
        SnapGuide? guideX = null;
        if (clamped.X != anchor.X)
        {
            bool rightwards = clamped.X > anchor.X;
            int minAllowed = rightwards ? anchor.X + 1 : monitorBounds.Left;
            int maxAllowed = rightwards ? monitorBounds.Right : anchor.X - 1;
            SnapTarget? match = FindNearest(targets.XTargets, clamped.X, thresholdPx, minAllowed, maxAllowed);
            if (match is SnapTarget target)
            {
                x = target.Coordinate;
                guideX = new SnapGuide(0, target.Coordinate, target.Kind, Math.Abs(target.Coordinate - clamped.X));
            }
        }

        int y = clamped.Y;
        SnapGuide? guideY = null;
        if (clamped.Y != anchor.Y)
        {
            bool downwards = clamped.Y > anchor.Y;
            int minAllowed = downwards ? anchor.Y + 1 : monitorBounds.Top;
            int maxAllowed = downwards ? monitorBounds.Bottom : anchor.Y - 1;
            SnapTarget? match = FindNearest(targets.YTargets, clamped.Y, thresholdPx, minAllowed, maxAllowed);
            if (match is SnapTarget target)
            {
                y = target.Coordinate;
                guideY = new SnapGuide(1, target.Coordinate, target.Kind, Math.Abs(target.Coordinate - clamped.Y));
            }
        }

        return new SnapOutcome(new PixelPoint(x, y), guideX, guideY);
    }

    public static ResizeSnapOutcome SnapResize(
        PixelRect proposed,
        SelectionHandle handle,
        PixelRect monitorBounds,
        SnapTargetSet targets,
        int thresholdPx = DefaultThresholdPx,
        bool enabled = true,
        bool bypass = false)
    {
        ArgumentNullException.ThrowIfNull(targets);

        if (handle == SelectionHandle.None || proposed.IsEmpty || monitorBounds.IsEmpty || !IsActive(enabled, bypass, thresholdPx))
        {
            return new ResizeSnapOutcome(proposed, null, null);
        }

        int minWidth = Math.Min(SelectionInteraction.MinSelectionSize, monitorBounds.Width);
        int minHeight = Math.Min(SelectionInteraction.MinSelectionSize, monitorBounds.Height);

        int left = proposed.Left;
        int top = proposed.Top;
        int right = proposed.Right;
        int bottom = proposed.Bottom;
        SnapGuide? guideX = null;
        SnapGuide? guideY = null;

        bool movesLeft = handle is SelectionHandle.TopLeft or SelectionHandle.Left or SelectionHandle.BottomLeft;
        bool movesRight = handle is SelectionHandle.TopRight or SelectionHandle.Right or SelectionHandle.BottomRight;
        bool movesTop = handle is SelectionHandle.TopLeft or SelectionHandle.Top or SelectionHandle.TopRight;
        bool movesBottom = handle is SelectionHandle.BottomLeft or SelectionHandle.Bottom or SelectionHandle.BottomRight;

        if (movesLeft)
        {
            SnapTarget? match = FindNearest(targets.XTargets, left, thresholdPx, monitorBounds.Left, proposed.Right - minWidth);
            if (match is SnapTarget target)
            {
                left = target.Coordinate;
                guideX = new SnapGuide(0, target.Coordinate, target.Kind, Math.Abs(target.Coordinate - proposed.Left));
            }
        }
        else if (movesRight)
        {
            SnapTarget? match = FindNearest(targets.XTargets, right, thresholdPx, proposed.Left + minWidth, monitorBounds.Right);
            if (match is SnapTarget target)
            {
                right = target.Coordinate;
                guideX = new SnapGuide(0, target.Coordinate, target.Kind, Math.Abs(target.Coordinate - proposed.Right));
            }
        }

        if (movesTop)
        {
            SnapTarget? match = FindNearest(targets.YTargets, top, thresholdPx, monitorBounds.Top, proposed.Bottom - minHeight);
            if (match is SnapTarget target)
            {
                top = target.Coordinate;
                guideY = new SnapGuide(1, target.Coordinate, target.Kind, Math.Abs(target.Coordinate - proposed.Top));
            }
        }
        else if (movesBottom)
        {
            SnapTarget? match = FindNearest(targets.YTargets, bottom, thresholdPx, proposed.Top + minHeight, monitorBounds.Bottom);
            if (match is SnapTarget target)
            {
                bottom = target.Coordinate;
                guideY = new SnapGuide(1, target.Coordinate, target.Kind, Math.Abs(target.Coordinate - proposed.Bottom));
            }
        }

        return new ResizeSnapOutcome(PixelRect.FromLtrb(left, top, right, bottom), guideX, guideY);
    }

    /// <summary>
    /// 在候选线中找距离 edge 最近、且在 [minAllowed, maxAllowed] 内、距离不超过 threshold 的目标。
    /// 距离相同时优先显示器边界，其次取坐标较小者，保证结果确定。
    /// </summary>
    private static SnapTarget? FindNearest(IReadOnlyList<SnapTarget> targets, int edge, int thresholdPx, int minAllowed, int maxAllowed)
    {
        if (minAllowed > maxAllowed)
        {
            return null;
        }

        SnapTarget? best = null;
        int bestDistance = int.MaxValue;

        foreach (SnapTarget target in targets)
        {
            int coordinate = target.Coordinate;
            if (coordinate < minAllowed || coordinate > maxAllowed)
            {
                continue;
            }

            int distance = Math.Abs(coordinate - edge);
            if (distance > thresholdPx)
            {
                continue;
            }

            if (best is null || IsBetter(target, distance, best.Value, bestDistance))
            {
                best = target;
                bestDistance = distance;
            }
        }

        return best;
    }

    private static bool IsBetter(SnapTarget candidate, int candidateDistance, SnapTarget currentBest, int currentBestDistance)
    {
        if (candidateDistance != currentBestDistance)
        {
            return candidateDistance < currentBestDistance;
        }

        if (candidate.Kind != currentBest.Kind)
        {
            return candidate.Kind == SnapTargetKind.MonitorEdge;
        }

        return candidate.Coordinate < currentBest.Coordinate;
    }
}
