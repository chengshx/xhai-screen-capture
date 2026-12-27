using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Selection;

public enum SelectionHandle
{
    None,
    TopLeft,
    Top,
    TopRight,
    Right,
    BottomRight,
    Bottom,
    BottomLeft,
    Left,
}

/// <summary>选区拖拽、句柄命中、缩放与方向键微移的纯几何逻辑。</summary>
public static class SelectionInteraction
{
    /// <summary>选区最小尺寸（物理像素）。</summary>
    public const int MinSelectionSize = 8;

    /// <summary>判断按下到抬起是否算“单击”而非拖拽。</summary>
    public static bool IsClick(PixelPoint anchor, PixelPoint current, int thresholdPx) =>
        Math.Abs(anchor.X - current.X) < thresholdPx && Math.Abs(anchor.Y - current.Y) < thresholdPx;

    /// <summary>从锚点到当前点构造选区，自动规范化并限制在显示器范围内。</summary>
    public static PixelRect NormalizeSelection(PixelPoint anchor, PixelPoint current, PixelRect bounds)
    {
        var a = ClampInclusive(anchor, bounds);
        var b = ClampInclusive(current, bounds);
        return PixelRect.FromPoints(a, b);
    }

    /// <summary>命中选区句柄：四角优先，其次四边；平面坐标采用半开区间语义（右/下边界为 Right/Bottom）。</summary>
    public static SelectionHandle HitTestHandle(PixelRect selection, PixelPoint point, int tolerancePx)
    {
        if (selection.IsEmpty || tolerancePx < 0)
        {
            return SelectionHandle.None;
        }

        bool nearLeft = Math.Abs(point.X - selection.Left) <= tolerancePx;
        bool nearRight = Math.Abs(point.X - selection.Right) <= tolerancePx;
        bool nearTop = Math.Abs(point.Y - selection.Top) <= tolerancePx;
        bool nearBottom = Math.Abs(point.Y - selection.Bottom) <= tolerancePx;
        bool inX = point.X >= selection.Left - tolerancePx && point.X <= selection.Right + tolerancePx;
        bool inY = point.Y >= selection.Top - tolerancePx && point.Y <= selection.Bottom + tolerancePx;

        // 四角优先：在所有处于容差方块内的角中取离指针最近的一个。
        // 这样即使选区缩小到最小尺寸（小于 2 倍容差），四个角仍然都能被准确命中。
        SelectionHandle bestCorner = SelectionHandle.None;
        long bestDistance = long.MaxValue;
        ConsiderCorner(SelectionHandle.TopLeft, selection.Left, selection.Top);
        ConsiderCorner(SelectionHandle.TopRight, selection.Right, selection.Top);
        ConsiderCorner(SelectionHandle.BottomRight, selection.Right, selection.Bottom);
        ConsiderCorner(SelectionHandle.BottomLeft, selection.Left, selection.Bottom);
        if (bestCorner != SelectionHandle.None)
        {
            return bestCorner;
        }

        if (nearTop && point.X >= selection.Left && point.X <= selection.Right) return SelectionHandle.Top;
        if (nearRight && inY) return SelectionHandle.Right;
        if (nearBottom && point.X >= selection.Left && point.X <= selection.Right) return SelectionHandle.Bottom;
        if (nearLeft && inY) return SelectionHandle.Left;

        return SelectionHandle.None;

        void ConsiderCorner(SelectionHandle handle, int cornerX, int cornerY)
        {
            int dx = point.X - cornerX;
            int dy = point.Y - cornerY;
            if (Math.Abs(dx) > tolerancePx || Math.Abs(dy) > tolerancePx)
            {
                return;
            }

            long distance = (long)dx * dx + (long)dy * dy;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestCorner = handle;
            }
        }
    }

    /// <summary>
    /// 拖动句柄调整选区。对边保持不动，活动边限制在显示器范围内且不越过对边（保留最小尺寸）。
    /// </summary>
    public static PixelRect Resize(PixelRect selection, SelectionHandle handle, PixelPoint current, PixelRect bounds, int minSize = MinSelectionSize)
    {
        if (handle == SelectionHandle.None || selection.IsEmpty || bounds.IsEmpty)
        {
            return selection;
        }

        if (minSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(minSize), "最小尺寸必须大于 0。");
        }

        int effectiveMinW = Math.Min(minSize, bounds.Width);
        int effectiveMinH = Math.Min(minSize, bounds.Height);

        int x = Math.Clamp(current.X, bounds.Left, bounds.Right);
        int y = Math.Clamp(current.Y, bounds.Top, bounds.Bottom);

        int left = selection.Left;
        int top = selection.Top;
        int right = selection.Right;
        int bottom = selection.Bottom;

        switch (handle)
        {
            case SelectionHandle.TopLeft:
                left = ClampSafe(x, bounds.Left, Math.Max(bounds.Left, right - effectiveMinW));
                top = ClampSafe(y, bounds.Top, Math.Max(bounds.Top, bottom - effectiveMinH));
                break;
            case SelectionHandle.Top:
                top = ClampSafe(y, bounds.Top, Math.Max(bounds.Top, bottom - effectiveMinH));
                break;
            case SelectionHandle.TopRight:
                right = ClampSafe(x, Math.Min(bounds.Right, left + effectiveMinW), bounds.Right);
                top = ClampSafe(y, bounds.Top, Math.Max(bounds.Top, bottom - effectiveMinH));
                break;
            case SelectionHandle.Right:
                right = ClampSafe(x, Math.Min(bounds.Right, left + effectiveMinW), bounds.Right);
                break;
            case SelectionHandle.BottomRight:
                right = ClampSafe(x, Math.Min(bounds.Right, left + effectiveMinW), bounds.Right);
                bottom = ClampSafe(y, Math.Min(bounds.Bottom, top + effectiveMinH), bounds.Bottom);
                break;
            case SelectionHandle.Bottom:
                bottom = ClampSafe(y, Math.Min(bounds.Bottom, top + effectiveMinH), bounds.Bottom);
                break;
            case SelectionHandle.BottomLeft:
                left = ClampSafe(x, bounds.Left, Math.Max(bounds.Left, right - effectiveMinW));
                bottom = ClampSafe(y, Math.Min(bounds.Bottom, top + effectiveMinH), bounds.Bottom);
                break;
            case SelectionHandle.Left:
                left = ClampSafe(x, bounds.Left, Math.Max(bounds.Left, right - effectiveMinW));
                break;
        }

        return PixelRect.FromLtrb(left, top, right, bottom);
    }

    /// <summary>按方向键微移选区（保持尺寸不变），碰到显示器边界时停住。</summary>
    public static PixelRect Move(PixelRect selection, int dx, int dy, PixelRect bounds)
    {
        if (selection.IsEmpty || bounds.IsEmpty)
        {
            return selection;
        }

        int minDx = bounds.Left - selection.Left;
        int maxDx = bounds.Right - selection.Right;
        int minDy = bounds.Top - selection.Top;
        int maxDy = bounds.Bottom - selection.Bottom;

        int clampedDx = minDx <= maxDx ? Math.Clamp(dx, minDx, maxDx) : 0;
        int clampedDy = minDy <= maxDy ? Math.Clamp(dy, minDy, maxDy) : 0;
        return selection.Translate(clampedDx, clampedDy);
    }

    private static PixelPoint ClampInclusive(PixelPoint point, PixelRect bounds) =>
        new(Math.Clamp(point.X, bounds.Left, bounds.Right), Math.Clamp(point.Y, bounds.Top, bounds.Bottom));

    private static int ClampSafe(int value, int min, int max) =>
        min > max ? min : Math.Clamp(value, min, max);
}
