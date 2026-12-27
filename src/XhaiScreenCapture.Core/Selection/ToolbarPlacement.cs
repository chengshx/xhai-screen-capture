using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Selection;

public enum ToolbarDock
{
    Below,
    Above,
    Inside,
}

/// <summary>工具栏在覆盖窗口内的位置，单位为 DIP（WPF 布局单位）。</summary>
public readonly record struct ToolbarPlacementResult(double Left, double Top, ToolbarDock Dock);

/// <summary>
/// 工具栏定位：默认在选区下方居中；下方空间不足时移到上方；上方也不足时移入选区内部。
/// 全程按所在显示器 DPI 把物理像素选区换算成 DIP，再与 DIP 尺寸的工具栏比较。
/// </summary>
public static class ToolbarPlacement
{
    public const double DefaultGapDip = 8.0;
    public const double DefaultEdgeMarginDip = 8.0;

    public static ToolbarPlacementResult Compute(
        PixelRect selectionGlobal,
        MonitorInfo monitor,
        double toolbarWidthDip,
        double toolbarHeightDip,
        double gapDip = DefaultGapDip,
        double edgeMarginDip = DefaultEdgeMarginDip)
    {
        ArgumentNullException.ThrowIfNull(monitor);
        if (monitor.ScaleX <= 0 || monitor.ScaleY <= 0)
        {
            throw new ArgumentException("显示器缩放比例必须大于 0。", nameof(monitor));
        }

        double toolbarW = Math.Max(0, toolbarWidthDip);
        double toolbarH = Math.Max(0, toolbarHeightDip);
        double gap = Math.Max(0, gapDip);
        double margin = Math.Max(0, edgeMarginDip);

        double selLeft = (selectionGlobal.Left - monitor.Bounds.Left) / monitor.ScaleX;
        double selTop = (selectionGlobal.Top - monitor.Bounds.Top) / monitor.ScaleY;
        double selRight = (selectionGlobal.Right - monitor.Bounds.Left) / monitor.ScaleX;
        double selBottom = (selectionGlobal.Bottom - monitor.Bounds.Top) / monitor.ScaleY;

        double monitorW = monitor.Bounds.Width / monitor.ScaleX;
        double monitorH = monitor.Bounds.Height / monitor.ScaleY;

        double desiredLeft = (selLeft + selRight - toolbarW) / 2.0;
        double maxLeft = monitorW - toolbarW - margin;
        double left = maxLeft < margin
            ? Math.Max(0, (monitorW - toolbarW) / 2.0)
            : Math.Clamp(desiredLeft, margin, maxLeft);

        double top;
        ToolbarDock dock;

        if (selBottom + gap + toolbarH <= monitorH - margin)
        {
            dock = ToolbarDock.Below;
            top = selBottom + gap;
        }
        else if (selTop - gap - toolbarH >= margin)
        {
            dock = ToolbarDock.Above;
            top = selTop - gap - toolbarH;
        }
        else
        {
            dock = ToolbarDock.Inside;
            // 优先贴近选区底部内侧，其次向内收；空间实在不够时保证工具栏完整落在显示器内。
            top = selBottom - gap - toolbarH;
            if (top < selTop + gap)
            {
                top = selTop + gap;
            }

            if (top + toolbarH > monitorH)
            {
                top = monitorH - toolbarH;
            }

            top = Math.Max(0, top);
        }

        return new ToolbarPlacementResult(left, top, dock);
    }
}
