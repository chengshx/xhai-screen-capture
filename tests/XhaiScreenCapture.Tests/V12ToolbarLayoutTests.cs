using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// v0.12 工具栏去大空白：默认标签两行时宽度按内容收缩（不再固定 1460），第一行工具与捕获扩展仅隔正常分隔线间距，
/// 第二行 4 组在同一内容宽内 space-between 均布（剩余宽度平均分摊为 3 个相等组间距，无大空洞）。
/// </summary>
public class V12ToolbarLayoutTests
{
    private static double Row2Gap(ToolbarWrapResult layout)
    {
        ToolbarGroupPlacement colors = layout.GetGroup(ToolbarGroupId.Colors);
        ToolbarGroupPlacement widths = layout.GetGroup(ToolbarGroupId.Widths);
        ToolbarGroupPlacement history = layout.GetGroup(ToolbarGroupId.History);
        ToolbarGroupPlacement actions = layout.GetGroup(ToolbarGroupId.Actions);
        double gap1 = widths.XDip - (colors.XDip + colors.WidthDip);
        double gap2 = history.XDip - (widths.XDip + widths.WidthDip);
        double gap3 = actions.XDip - (history.XDip + history.WidthDip);
        Assert.Equal(gap1, gap2, 4);
        Assert.Equal(gap1, gap3, 4);
        return gap1;
    }

    [Fact]
    public void ToolbarWidth_ShrinksToContent_At1460Labels()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1460, showLabels: true);

        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(1460, layout.ToolbarMaxWidthDip, 6);
        Assert.Equal(1354, layout.ToolbarWidthDip, 6); // 内容 1332 + 22 边框/内边距（v0.14 新增选择工具）
        Assert.Equal(1332, layout.InnerWidthDip, 6);
        Assert.Equal(ToolbarLayout.ChromeHorizontalWidthDip, 22, 6);
        Assert.Equal(layout.ToolbarWidthDip, layout.InnerWidthDip + ToolbarLayout.ChromeHorizontalWidthDip, 6);
        Assert.True(layout.ToolbarWidthDip < layout.ToolbarMaxWidthDip);
        Assert.True(layout.ToolbarWidthDip < ToolbarLayout.MaxWidthFloorDip);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(2, layout.RowWidthsDip.Count);
        Assert.Equal(1332, layout.RowWidthsDip[0], 6);
        Assert.Equal(1096, layout.RowWidthsDip[1], 6);
        Assert.Equal(layout.FullContentWidthDip, layout.RowWidthsDip.Sum(), 6);
    }

    [Theory]
    [InlineData(1460, 1354)]
    [InlineData(1500, 1354)] // 更宽的可用空间同样按内容收缩（不随选区变宽）
    [InlineData(1600, 1354)]
    [InlineData(1400, 1354)] // 可用宽 >= 内容+边框 -> 收缩到 1354
    [InlineData(1354, 1354)] // 恰好容纳两行
    public void LabelsTwoRow_ShrinksToContentWidth_RegardlessOfExtraAvailableWidth(double maxWidth, double expectedToolbarWidth)
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);

        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(expectedToolbarWidth, layout.ToolbarWidthDip, 6);
        Assert.Equal(1332, layout.InnerWidthDip, 6);
        Assert.Equal(1332, layout.GetGroup(ToolbarGroupId.Actions).XDip + layout.GetGroup(ToolbarGroupId.Actions).WidthDip, 6);
        Assert.Equal(1332, layout.GetGroup(ToolbarGroupId.Capture).XDip + 306, 6);
        Assert.True(Row2Gap(layout) <= 90);
    }

    [Fact]
    public void Row1_ToolsAndCapture_HaveOnlyNormalSeparatorGap_NoLargeHole()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1460, showLabels: true);
        ToolbarGroupPlacement mosaic = layout.GetGroup(ToolbarGroupId.ToolMosaic);
        ToolbarGroupPlacement capture = layout.GetGroup(ToolbarGroupId.Capture);

        // 工具组（含尾随分隔线 16）末尾 = 捕获扩展组起点；不再有 170+ DIP 空洞。
        Assert.Equal(mosaic.XDip + mosaic.WidthDip, capture.XDip, 6);
        Assert.Equal(1026, capture.XDip, 6);
        Assert.Equal(0, capture.XDip - (mosaic.XDip + mosaic.WidthDip), 6);

        // 最后一个工具按钮内容末端到捕获扩展组起点 = 1 条分隔线槽（16 DIP，处于正常 12–20 范围）。
        double gap = capture.XDip - (mosaic.XDip + mosaic.WidthDip - ToolbarLayout.SeparatorSlotWidthDip);
        Assert.Equal(ToolbarLayout.SeparatorSlotWidthDip, gap, 6);
        Assert.InRange(gap, 12, 20);
        Assert.True(gap <= 24);

        // 工具子组内部仍连续排列，第一行内容右边界即工具栏内容右边界。
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.ToolShapes).XDip, 6);
        Assert.Equal(440, layout.GetGroup(ToolbarGroupId.ToolBrush).XDip, 6);
        Assert.Equal(616, layout.GetGroup(ToolbarGroupId.ToolText).XDip, 6);
        Assert.Equal(792, mosaic.XDip, 6);
        Assert.Equal(layout.InnerWidthDip, capture.XDip + capture.WidthDip, 6);
    }

    [Fact]
    public void Row2_SpaceBetween_AllGapsEqual_NoLargeBlank_ActionsRightAligned()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1460, showLabels: true);
        ToolbarGroupPlacement colors = layout.GetGroup(ToolbarGroupId.Colors);
        ToolbarGroupPlacement widths = layout.GetGroup(ToolbarGroupId.Widths);
        ToolbarGroupPlacement history = layout.GetGroup(ToolbarGroupId.History);
        ToolbarGroupPlacement actions = layout.GetGroup(ToolbarGroupId.Actions);

        double gap = Row2Gap(layout);
        Assert.Equal(236.0 / 3.0, gap, 4); // (1332 - (386+238+192+280)) / 3
        Assert.InRange(gap, 0, 90);        // 无大空洞（远小于 v0.11 的 300+ DIP）
        Assert.True(gap <= 90);

        Assert.Equal(0, colors.XDip, 6);
        Assert.Equal(386, colors.WidthDip, 6);
        Assert.Equal(386 + gap, widths.XDip, 4);
        Assert.Equal(386 + gap + 238 + gap, history.XDip, 4);
        Assert.Equal(layout.InnerWidthDip - 280, actions.XDip, 4);
        Assert.Equal(layout.InnerWidthDip, actions.XDip + actions.WidthDip, 4);
        Assert.Equal(386 + 238 + 192 + 280 + 3 * gap, layout.InnerWidthDip, 6);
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
    public void At658And860Selections_On100To150Percent_ShrinksAndJustifies_WithPlacementBelowSelection(
        double scale, int physicalWidth, int selectionWidthDip)
    {
        double monitorWidthDip = physicalWidth / scale;
        double maxWidth = ToolbarLayout.ComputeMaxWidth(monitorWidthDip, selectionWidthDip);
        Assert.Equal(1460, maxWidth, 6);

        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);
        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(1354, layout.ToolbarWidthDip, 6);
        Assert.Equal(1332, layout.InnerWidthDip, 6);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(ToolbarLayout.SeparatorSlotWidthDip, layout.GetGroup(ToolbarGroupId.Capture).XDip - layout.GetGroup(ToolbarGroupId.ToolMosaic).XDip - layout.GetGroup(ToolbarGroupId.ToolMosaic).WidthDip + ToolbarLayout.SeparatorSlotWidthDip, 6);
        Assert.Equal(236.0 / 3.0, Row2Gap(layout), 4);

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
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1460, showLabels: false);

        Assert.False(layout.IsTwoRowLayout);
        Assert.Equal(1460, layout.ToolbarWidthDip, 6);
        Assert.Equal(1438, layout.InnerWidthDip, 6);
        Assert.Equal(60, layout.HeightDip, 6);
        Assert.Equal(1, layout.RowCount);
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.ToolShapes).XDip, 6);
        Assert.Equal(250, layout.GetGroup(ToolbarGroupId.ToolBrush).XDip, 6);
        Assert.Equal(350, layout.GetGroup(ToolbarGroupId.ToolText).XDip, 6);
        Assert.Equal(450, layout.GetGroup(ToolbarGroupId.ToolMosaic).XDip, 6);
        Assert.Equal(566, layout.GetGroup(ToolbarGroupId.Colors).XDip, 6);
        Assert.Equal(832, layout.GetGroup(ToolbarGroupId.Widths).XDip, 6);
        Assert.Equal(998, layout.GetGroup(ToolbarGroupId.History).XDip, 6);
        Assert.Equal(1114, layout.GetGroup(ToolbarGroupId.Capture).XDip, 6);
        Assert.Equal(1272, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(1430, layout.RowWidthsDip[0], 6);
    }

    [Theory]
    [InlineData(1353)]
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
        Assert.Equal(386, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(306, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(layout.InnerWidthDip, layout.GetGroup(ToolbarGroupId.Actions).XDip + layout.GetGroup(ToolbarGroupId.Actions).WidthDip, 6);
        Assert.True(layout.GetGroup(ToolbarGroupId.Capture).Row >= 1);
        Assert.Equal(layout.RowCount - 1, layout.GetGroup(ToolbarGroupId.Actions).Row);
        Assert.All(layout.RowWidthsDip, width => Assert.True(width <= layout.InnerWidthDip + 0.0001));
    }
}
