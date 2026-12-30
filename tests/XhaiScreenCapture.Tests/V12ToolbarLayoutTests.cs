using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// 工具栏去大空白（v0.24 最终版）：默认标签两行时宽度按内容收缩到两行中较宽者（第 1 行）；除「保存/完成/取消」
/// 操作组默认右对齐贴第二行右端（与第一行右端对齐）外，各组从左到右紧挨排列（仅正常小组间距 + 分隔线，
/// 不做 space-between 均布）；第二行左侧组与右侧操作组之间的空白保留。
/// </summary>
public class V12ToolbarLayoutTests
{
    private static double Row2LeftGap(ToolbarWrapResult layout)
    {
        ToolbarGroupPlacement colors = layout.GetGroup(ToolbarGroupId.Colors);
        ToolbarGroupPlacement widths = layout.GetGroup(ToolbarGroupId.Widths);
        ToolbarGroupPlacement history = layout.GetGroup(ToolbarGroupId.History);
        double gap1 = widths.XDip - (colors.XDip + colors.WidthDip);
        double gap2 = history.XDip - (widths.XDip + widths.WidthDip);
        Assert.Equal(gap1, gap2, 4);
        return gap1;
    }

    private static double Row2ActionsGap(ToolbarWrapResult layout)
    {
        ToolbarGroupPlacement history = layout.GetGroup(ToolbarGroupId.History);
        ToolbarGroupPlacement actions = layout.GetGroup(ToolbarGroupId.Actions);
        return actions.XDip - (history.XDip + history.WidthDip);
    }

    [Fact]
    public void ToolbarWidth_ShrinksToContent_At1680Labels()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: true);

        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(1680, layout.ToolbarMaxWidthDip, 6);
        Assert.Equal(1600, layout.ToolbarWidthDip, 6); // 内容 1578（第 1 行）+ 22 边框/内边距
        Assert.Equal(1578, layout.InnerWidthDip, 6);
        Assert.Equal(ToolbarLayout.ChromeHorizontalWidthDip, 22, 6);
        Assert.Equal(layout.ToolbarWidthDip, layout.InnerWidthDip + ToolbarLayout.ChromeHorizontalWidthDip, 6);
        Assert.True(layout.ToolbarWidthDip < layout.ToolbarMaxWidthDip);
        Assert.True(layout.ToolbarWidthDip < ToolbarLayout.MaxWidthFloorDip);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(2, layout.RowWidthsDip.Count);
        Assert.Equal(1578, layout.RowWidthsDip[0], 6);
        Assert.Equal(1198, layout.RowWidthsDip[1], 6);
        Assert.Equal(layout.FullContentWidthDip, layout.RowWidthsDip.Sum(), 6);
    }

    [Theory]
    [InlineData(1680, 1600)]
    [InlineData(1660, 1600)] // 更宽的可用空间同样按内容收缩（不随选区变宽）
    [InlineData(1700, 1600)]
    [InlineData(1650, 1600)]
    [InlineData(1600, 1600)] // 恰好容纳两行
    public void LabelsTwoRow_ShrinksToContentWidth_RegardlessOfExtraAvailableWidth(double maxWidth, double expectedToolbarWidth)
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);

        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(expectedToolbarWidth, layout.ToolbarWidthDip, 6);
        Assert.Equal(1578, layout.InnerWidthDip, 6);
        Assert.Equal(1578, layout.GetGroup(ToolbarGroupId.Capture).XDip + layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(1298, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(layout.InnerWidthDip, layout.GetGroup(ToolbarGroupId.Actions).XDip + layout.GetGroup(ToolbarGroupId.Actions).WidthDip, 6);
        Assert.Equal(0, Row2LeftGap(layout), 4);
        // 左侧组与右对齐操作组之间保留空白 380 DIP（后续加功能可逐步填充）。
        Assert.Equal(380, Row2ActionsGap(layout), 6);
    }

    [Fact]
    public void Row1_ToolsAndCapture_LeftAligned_OnlyNormalSeparatorGap_NoLargeHole()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: true);
        ToolbarGroupPlacement mosaic = layout.GetGroup(ToolbarGroupId.ToolMosaic);
        ToolbarGroupPlacement capture = layout.GetGroup(ToolbarGroupId.Capture);

        // 工具组（含尾随分隔线 16）末尾 = 捕获扩展组起点 1026：从左到右紧挨排列，不贴右端、无空洞。
        Assert.Equal(mosaic.XDip + mosaic.WidthDip, capture.XDip, 6);
        Assert.Equal(1026, capture.XDip, 6);
        Assert.Equal(0, capture.XDip - (mosaic.XDip + mosaic.WidthDip), 6);

        // 最后一个工具按钮内容末端到捕获扩展组起点 = 1 条分隔线槽（16 DIP，处于正常 12–20 范围）。
        double gap = capture.XDip - (mosaic.XDip + mosaic.WidthDip - ToolbarLayout.SeparatorSlotWidthDip);
        Assert.Equal(ToolbarLayout.SeparatorSlotWidthDip, gap, 6);
        Assert.InRange(gap, 12, 20);

        // 工具子组内部仍连续排列；第 1 行内容右边界 = 工具栏内容右边界（第 1 行为较宽行）。
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.ToolShapes).XDip, 6);
        Assert.Equal(440, layout.GetGroup(ToolbarGroupId.ToolBrush).XDip, 6);
        Assert.Equal(616, layout.GetGroup(ToolbarGroupId.ToolText).XDip, 6);
        Assert.Equal(792, mosaic.XDip, 6);
        Assert.Equal(layout.InnerWidthDip, capture.XDip + capture.WidthDip, 6);
        Assert.Equal(552, capture.WidthDip, 6);
    }

    [Fact]
    public void Row2_LeftAlignedCompact_ActionsRightAligned_MiddleBlankReserved()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: true);
        ToolbarGroupPlacement colors = layout.GetGroup(ToolbarGroupId.Colors);
        ToolbarGroupPlacement widths = layout.GetGroup(ToolbarGroupId.Widths);
        ToolbarGroupPlacement history = layout.GetGroup(ToolbarGroupId.History);
        ToolbarGroupPlacement actions = layout.GetGroup(ToolbarGroupId.Actions);

        // v0.24：不做 space-between 均布；左侧三组从左到右紧挨排列（分隔线包含在组宽内），组间距恒为 0。
        Assert.Equal(0, Row2LeftGap(layout), 6);

        Assert.Equal(0, colors.XDip, 6);
        Assert.Equal(488, colors.WidthDip, 6);
        Assert.Equal(488, widths.XDip, 6);
        Assert.Equal(238, widths.WidthDip, 6);
        Assert.Equal(726, history.XDip, 6);
        Assert.Equal(192, history.WidthDip, 6);
        Assert.Equal(918, history.XDip + history.WidthDip, 6);
        // 操作组默认右对齐贴第二行右端（与第一行右端对齐）。
        Assert.Equal(1298, actions.XDip, 6);
        Assert.Equal(280, actions.WidthDip, 6);
        Assert.Equal(layout.InnerWidthDip, actions.XDip + actions.WidthDip, 6);
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Actions));
        Assert.Equal(488 + 238 + 192 + 280, layout.RowWidthsDip[1], 6);
        // 左侧组与右侧操作组之间保留空白 = 1298 - 918 = 380 DIP（预期留白，供后续功能逐步填充）。
        double middleBlank = Row2ActionsGap(layout);
        Assert.Equal(380, middleBlank, 6);
        Assert.True(middleBlank > 0);
        Assert.Equal(1, colors.Row);
        Assert.Equal(1, widths.Row);
        Assert.Equal(1, history.Row);
        Assert.Equal(1, actions.Row);
    }

    [Theory]
    [InlineData(1.0, 2560, 658)]
    [InlineData(1.0, 2560, 860)]
    [InlineData(1.25, 2560, 658)]
    [InlineData(1.5, 2560, 658)]
    [InlineData(1.5, 2560, 860)]
    public void At658And860Selections_On100To150Percent_ShrinksAndStaysLeftAligned_WithPlacementBelowSelection(
        double scale, int physicalWidth, int selectionWidthDip)
    {
        double monitorWidthDip = physicalWidth / scale;
        double maxWidth = ToolbarLayout.ComputeMaxWidth(monitorWidthDip, selectionWidthDip);
        Assert.Equal(1680, maxWidth, 6);

        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);
        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(1600, layout.ToolbarWidthDip, 6);
        Assert.Equal(1578, layout.InnerWidthDip, 6);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.Capture).XDip - layout.GetGroup(ToolbarGroupId.ToolMosaic).XDip - layout.GetGroup(ToolbarGroupId.ToolMosaic).WidthDip, 6);
        Assert.Equal(0, Row2LeftGap(layout), 4);
        Assert.Equal(380, Row2ActionsGap(layout), 6);

        var monitor = new MonitorInfo(
            "DISPLAY1",
            new PixelRect(0, 0, physicalWidth, (int)Math.Round(1440 * scale)),
            new PixelRect(0, 0, physicalWidth, (int)Math.Round((1440 - 48) * scale)),
            (uint)Math.Round(96 * scale),
            (uint)Math.Round(96 * scale),
            true);
        var selection = new PixelRect(
            (int)Math.Round(1000 * scale),
            (int)Math.Round(300 * scale),
            (int)Math.Round(selectionWidthDip * scale),
            (int)Math.Round(216 * scale));

        ToolbarPlacementResult placement = ToolbarPlacement.Compute(selection, monitor, layout.ToolbarWidthDip, layout.HeightDip);
        double monitorWidthDipNow = monitor.Bounds.Width / monitor.ScaleX;
        double monitorHeightDipNow = monitor.Bounds.Height / monitor.ScaleY;
        Assert.Equal(ToolbarDock.Below, placement.Dock);
        Assert.True(placement.Left >= 0);
        Assert.True(placement.Left + layout.ToolbarWidthDip <= monitorWidthDipNow + 0.001);
        Assert.Equal(300 + 216 + ToolbarPlacement.DefaultGapDip, placement.Top, 6);
        Assert.True(placement.Top + layout.HeightDip <= monitorHeightDipNow - ToolbarPlacement.DefaultEdgeMarginDip + 0.001);
    }

    [Fact]
    public void IconsOnly_SingleRow_WidthAndLayoutUnchangedFromV011()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: false);

        Assert.False(layout.IsTwoRowLayout);
        Assert.Equal(1680, layout.ToolbarWidthDip, 6);
        Assert.Equal(1658, layout.InnerWidthDip, 6);
        Assert.Equal(60, layout.HeightDip, 6);
        Assert.Equal(1, layout.RowCount);
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.ToolShapes).XDip, 6);
        Assert.Equal(250, layout.GetGroup(ToolbarGroupId.ToolBrush).XDip, 6);
        Assert.Equal(350, layout.GetGroup(ToolbarGroupId.ToolText).XDip, 6);
        Assert.Equal(450, layout.GetGroup(ToolbarGroupId.ToolMosaic).XDip, 6);
        Assert.Equal(566, layout.GetGroup(ToolbarGroupId.Colors).XDip, 6);
        Assert.Equal(882, layout.GetGroup(ToolbarGroupId.Widths).XDip, 6);
        Assert.Equal(1048, layout.GetGroup(ToolbarGroupId.History).XDip, 6);
        Assert.Equal(1164, layout.GetGroup(ToolbarGroupId.Capture).XDip, 6);
        Assert.Equal(250, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(1414, layout.GetGroup(ToolbarGroupId.Capture).XDip + 250, 6);
        Assert.Equal(1492, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(1580, layout.RowWidthsDip[0], 6);
    }

    [Theory]
    [InlineData(1599)]
    [InlineData(1265)]
    [InlineData(1244)]
    [InlineData(1184)]
    [InlineData(1104)]
    [InlineData(1000)]
    [InlineData(800)]
    public void NarrowLabels_FallbackToGroupedFlow_NotJustified_KeepsGroupAndColorsIntact(double maxWidth)
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);

        Assert.False(layout.IsTwoRowLayout);
        Assert.Equal(maxWidth, layout.ToolbarWidthDip, 6);
        Assert.Equal(layout.InnerWidthDip, layout.ToolbarWidthDip - 22, 6);
        Assert.Equal(ToolbarLayout.ComputeHeightDip(layout.RowCount), layout.HeightDip, 6);
        Assert.Equal(ToolbarLayout.MainGroups.Count + 1, layout.Groups.Count);
        Assert.Equal(488, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(552, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(layout.InnerWidthDip, layout.GetGroup(ToolbarGroupId.Actions).XDip + layout.GetGroup(ToolbarGroupId.Actions).WidthDip, 6);
        Assert.True(layout.GetGroup(ToolbarGroupId.Capture).Row >= 1);
        Assert.Equal(layout.RowCount - 1, layout.GetGroup(ToolbarGroupId.Actions).Row);
        Assert.All(layout.RowWidthsDip, width => Assert.True(width <= layout.InnerWidthDip + 0.0001));
    }
}
