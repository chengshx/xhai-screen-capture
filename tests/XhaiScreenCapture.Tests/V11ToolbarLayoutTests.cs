using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// v0.11 工具栏两行布局纯逻辑（v0.24 更新：两行全部左对齐紧挨排列、右侧允许留空，不做两端对齐/均布/右对齐）：
/// 第 1 行 11 个工具 + 捕获扩展组（长截图/贴图/提取文字/自动打码/识别二维码）紧接工具组；
/// 第 2 行左侧颜色 5 色/线宽/撤销重做从左到右紧挨排列；操作组（保存/完成/取消）默认右对齐贴第二行右端
/// （与第一行右端对齐），左侧组与操作组之间空白保留；
/// 行间距 8 DIP、总高 112 DIP；纯图标单行顺序布局不变；窄宽度回退为按组流式换行且颜色组永不拆行。
/// </summary>
public class V11ToolbarLayoutTests
{
    [Fact]
    public void RowGap_AndHeights_AreEightDipAndExpected()
    {
        Assert.Equal(8, ToolbarLayout.RowGapDip, 6);
        Assert.InRange(ToolbarLayout.RowGapDip, 6, 8);
        Assert.Equal(60, ToolbarLayout.ComputeHeightDip(1), 6);
        Assert.Equal(112, ToolbarLayout.ComputeHeightDip(2), 6);
        Assert.Equal(164, ToolbarLayout.ComputeHeightDip(3), 6);
        Assert.Equal(216, ToolbarLayout.ComputeHeightDip(4), 6);
        Assert.Equal(0, ToolbarLayout.ComputeHeightDip(0), 6);

        // 两行高度落在需求建议的 110–112 DIP 内，且 = 44×2 + 8 + 14 + 2。
        double twoRow = ToolbarLayout.ComputeHeightDip(2);
        Assert.Equal(112, twoRow, 6);
        Assert.InRange(twoRow, 110, 112);
    }

    [Fact]
    public void TwoRowLayout_At1680_Labels_LeftAlignedGroups_ActionsRightAligned()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: true);

        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(1680, layout.ToolbarMaxWidthDip, 6);
        Assert.Equal(1600, layout.ToolbarWidthDip, 6);   // 收缩宽度 = 1578 内容（第 1 行较宽）+ 22 边框/内边距
        Assert.Equal(1578, layout.InnerWidthDip, 6);
        Assert.Equal(ToolbarLayout.MainGroups.Count + 1, layout.Groups.Count);

        // 第一行：11 个工具（4 个不可拆子组，形状组含选择工具）左对齐：形状 0..440、画笔高亮 440..616、序号文字 616..792、马赛克 792..1026。
        ToolbarGroupPlacement shapes = layout.GetGroup(ToolbarGroupId.ToolShapes);
        ToolbarGroupPlacement brush = layout.GetGroup(ToolbarGroupId.ToolBrush);
        ToolbarGroupPlacement text = layout.GetGroup(ToolbarGroupId.ToolText);
        ToolbarGroupPlacement mosaic = layout.GetGroup(ToolbarGroupId.ToolMosaic);
        ToolbarGroupPlacement capture = layout.GetGroup(ToolbarGroupId.Capture);
        Assert.Equal(0, shapes.Row);
        Assert.Equal(0, brush.Row);
        Assert.Equal(0, text.Row);
        Assert.Equal(0, mosaic.Row);
        Assert.Equal(0, capture.Row);
        Assert.Equal(0, shapes.XDip, 6);
        Assert.Equal(440, brush.XDip, 6);
        Assert.Equal(616, text.XDip, 6);
        Assert.Equal(792, mosaic.XDip, 6);
        Assert.Equal(1026, mosaic.XDip + mosaic.WidthDip, 6);

        // 第一行：捕获扩展组 5 按钮（长截图/贴图/提取文字/自动打码/识别二维码，552 DIP）紧接工具组从左到右排列（不贴右端）。
        Assert.Equal(552, capture.WidthDip, 6);
        Assert.Equal(1026, capture.XDip, 6);
        Assert.Equal(mosaic.XDip + mosaic.WidthDip, capture.XDip, 6);
        Assert.Equal(layout.InnerWidthDip, capture.XDip + capture.WidthDip, 6);
        double toolButtonToCaptureGap = capture.XDip - (mosaic.XDip + mosaic.WidthDip - ToolbarLayout.SeparatorSlotWidthDip);
        Assert.Equal(ToolbarLayout.SeparatorSlotWidthDip, toolButtonToCaptureGap, 6);
        Assert.InRange(toolButtonToCaptureGap, 12, 20);

        // 第二行：左侧颜色/线宽/撤销重做从左到右紧挨排列（不拉伸）；操作组默认右对齐贴第二行右端，中间空白保留。
        ToolbarGroupPlacement colors = layout.GetGroup(ToolbarGroupId.Colors);
        ToolbarGroupPlacement widths = layout.GetGroup(ToolbarGroupId.Widths);
        ToolbarGroupPlacement history = layout.GetGroup(ToolbarGroupId.History);
        ToolbarGroupPlacement actions = layout.GetGroup(ToolbarGroupId.Actions);
        Assert.Equal(1, colors.Row);
        Assert.Equal(1, widths.Row);
        Assert.Equal(1, history.Row);
        Assert.Equal(1, actions.Row);
        Assert.Equal(0, colors.XDip, 6);
        Assert.Equal(488, colors.WidthDip, 6);
        Assert.Equal(488, widths.XDip, 6);
        Assert.Equal(238, widths.WidthDip, 6);
        Assert.Equal(726, history.XDip, 6);
        Assert.Equal(192, history.WidthDip, 6);
        Assert.Equal(layout.InnerWidthDip - 280, actions.XDip, 6);
        Assert.Equal(1298, actions.XDip, 6);
        Assert.Equal(280, actions.WidthDip, 6);
        Assert.Equal(layout.InnerWidthDip, actions.XDip + actions.WidthDip, 6);

        // 左侧三组间距均为 0（分隔线包含在各组宽度内），不再 space-between 均布拉伸；
        // 左侧组与右对齐操作组之间保留空白 1578 - 918 - 280 = 380 DIP（后续扩展空间）。
        Assert.Equal(0, widths.XDip - (colors.XDip + colors.WidthDip), 6);
        Assert.Equal(0, history.XDip - (widths.XDip + widths.WidthDip), 6);
        Assert.Equal(380, actions.XDip - (history.XDip + history.WidthDip), 6);

        // 所有分组在内容区内且组宽不变；行宽 = 行内分组宽之和（含右侧锚定组）。
        Assert.All(layout.Groups, group =>
        {
            Assert.True(group.XDip >= -0.001);
            Assert.True(group.XDip + group.WidthDip <= layout.InnerWidthDip + 0.001);
        });
        Assert.Equal(1578, layout.RowWidthsDip[0], 6); // 1026 工具 + 552 捕获扩展
        Assert.Equal(1198, layout.RowWidthsDip[1], 6); // 918 左 + 280 操作组
        Assert.Equal(layout.FullContentWidthDip, layout.RowWidthsDip.Sum(), 6);
        for (int row = 0; row < layout.RowCount; row++)
        {
            Assert.Equal(layout.RowWidthsDip[row], layout.Groups.Where(group => group.Row == row).Sum(group => group.WidthDip), 6);
        }

        // 工具栏宽度 = 两行中较宽者（第 1 行）；操作组右端与第 1 行右端对齐；左侧组与操作组之间留空 380 DIP。
        Assert.Equal(layout.RowWidthsDip[0], layout.InnerWidthDip, 6);
        Assert.Equal(layout.InnerWidthDip, actions.XDip + actions.WidthDip, 6);
        Assert.Equal(380, actions.XDip - (history.XDip + history.WidthDip), 6);
    }

    [Theory]
    [InlineData(1.0, 2560, 658)]
    [InlineData(1.0, 2560, 860)]
    [InlineData(1.25, 2560, 658)]
    [InlineData(1.5, 2560, 658)]
    [InlineData(1.5, 2560, 860)]
    public void TwoRowLayout_At658And860Selections_On100To150Percent_MatchesRequirements(
        double scale, int physicalWidth, int selectionWidthDip)
    {
        double monitorWidthDip = physicalWidth / scale;
        double maxWidth = ToolbarLayout.ComputeMaxWidth(monitorWidthDip, selectionWidthDip);
        Assert.Equal(1680, maxWidth, 6);

        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);
        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.InRange(layout.HeightDip, 110, 112);
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolShapes));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolMosaic));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.Capture));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Colors));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Widths));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.History));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Actions));
        Assert.Equal(layout.InnerWidthDip, layout.GetGroup(ToolbarGroupId.Capture).XDip + 552, 6);
        Assert.Equal(552, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(layout.InnerWidthDip - 280, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(488, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(8, ToolbarLayout.RowGapDip, 6);
    }

    [Theory]
    [InlineData(1.0, 2560, 1440, 658, 216)]
    [InlineData(1.0, 2560, 1440, 860, 216)]
    [InlineData(1.25, 2560, 1440, 658, 216)]
    [InlineData(1.5, 2560, 1440, 658, 216)]
    [InlineData(1.5, 2560, 1440, 860, 216)]
    public void TwoRowPlacement_StaysBelowSelection8Dip_AndFitsOnScreen(
        double scale, int physicalW, int physicalH, int selectionWidthDip, int selectionHeightDip)
    {
        var monitor = new MonitorInfo(
            "DISPLAY1",
            new PixelRect(0, 0, physicalW, physicalH),
            new PixelRect(0, 0, physicalW, physicalH - (int)Math.Round(48 * scale)),
            (uint)Math.Round(96 * scale),
            (uint)Math.Round(96 * scale),
            true);
        var selection = new PixelRect(
            (int)Math.Round(1000 * scale),
            (int)Math.Round(300 * scale),
            (int)Math.Round(selectionWidthDip * scale),
            (int)Math.Round(selectionHeightDip * scale));

        double maxWidth = ToolbarLayout.ComputeMaxWidth(monitor.Bounds.Width / monitor.ScaleX, selectionWidthDip);
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);
        Assert.Equal(1680, maxWidth, 6);
        Assert.Equal(112, layout.HeightDip, 6);

        // 放置时使用实际收缩后的工具栏宽（标签两行 = 1600 DIP 模型 / 实测约 1646 DIP），不再按最大宽 1680 占位。
        Assert.Equal(1600, layout.ToolbarWidthDip, 6);
        ToolbarPlacementResult placement = ToolbarPlacement.Compute(selection, monitor, layout.ToolbarWidthDip, layout.HeightDip);
        double monitorWidthDip = monitor.Bounds.Width / monitor.ScaleX;
        double monitorHeightDip = monitor.Bounds.Height / monitor.ScaleY;
        double selectionBottomDip = 300 + selectionHeightDip;

        Assert.Equal(ToolbarDock.Below, placement.Dock);
        Assert.True(placement.Left >= 0);
        Assert.True(placement.Left + layout.ToolbarWidthDip <= monitorWidthDip + 0.001);
        Assert.True(placement.Top >= selectionBottomDip + ToolbarPlacement.DefaultGapDip - 0.001);
        Assert.Equal(selectionBottomDip + ToolbarPlacement.DefaultGapDip, placement.Top, 6);
        Assert.True(placement.Top + layout.HeightDip <= monitorHeightDip - ToolbarPlacement.DefaultEdgeMarginDip + 0.001);
    }

    [Fact]
    public void IconsOnly_SingleRowOrderAndLayout_UnchangedFromV010()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: false);

        Assert.False(layout.IsTwoRowLayout);
        Assert.Equal(1, layout.RowCount);
        Assert.Equal(60, layout.HeightDip, 6);
        Assert.Equal(1680, layout.ToolbarMaxWidthDip, 6);
        Assert.Equal(1680, layout.ToolbarWidthDip, 6); // v0.17 纯图标满最大宽 1680（下限提升自 1520）
        Assert.Equal(1658, layout.InnerWidthDip, 6);
        Assert.Equal(1492, layout.WrapWidthDip, 6);
        Assert.All(layout.Groups, group => Assert.Equal(0, group.Row));

        // 纯图标保持 v0.10/v0.17 顺序：工具 → 颜色 → 线宽 → 撤销重做 → 捕获扩展 5 键，操作组最右。
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.ToolShapes).XDip, 6);
        Assert.Equal(250, layout.GetGroup(ToolbarGroupId.ToolBrush).XDip, 6);
        Assert.Equal(350, layout.GetGroup(ToolbarGroupId.ToolText).XDip, 6);
        Assert.Equal(450, layout.GetGroup(ToolbarGroupId.ToolMosaic).XDip, 6);
        Assert.Equal(566, layout.GetGroup(ToolbarGroupId.Colors).XDip, 6);
        Assert.Equal(316, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(882, layout.GetGroup(ToolbarGroupId.Widths).XDip, 6);
        Assert.Equal(1048, layout.GetGroup(ToolbarGroupId.History).XDip, 6);
        Assert.Equal(1164, layout.GetGroup(ToolbarGroupId.Capture).XDip, 6);
        Assert.Equal(250, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(1414, layout.GetGroup(ToolbarGroupId.Capture).XDip + 250, 6);
        Assert.Equal(1492, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(1658, layout.GetGroup(ToolbarGroupId.Actions).XDip + 166, 6);
        Assert.Equal(1580, layout.RowWidthsDip[0], 6);
        Assert.Equal(ToolbarLayout.EstimatedIconsOnlyWidthDip, layout.FullContentWidthDip + 22, 6);
    }

    [Theory]
    [InlineData(1244)]
    [InlineData(1184)]
    [InlineData(1104)]
    [InlineData(1050)]
    [InlineData(1000)]
    [InlineData(900)]
    [InlineData(800)]
    [InlineData(700)]
    [InlineData(620)]
    public void NarrowLabels_FallBackToGroupedFlow_CompactGroups_ColorsNeverSplit_ActionsBottomRight(double toolbarWidthDip)
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(toolbarWidthDip, showLabels: true);
        Assert.False(layout.IsTwoRowLayout);
        Assert.Equal(ToolbarLayout.MainGroups.Count + 1, layout.Groups.Count);
        Assert.Equal(layout.Groups.Count, layout.Groups.Select(group => group.Id).Distinct().Count());
        Assert.True(layout.WrapWidthDip <= layout.InnerWidthDip);

        // 组永不拆行：颜色组（5 色 + 自定义）单 placement、整组宽度 488；捕获扩展组单 placement 552。
        ToolbarGroupPlacement colors = Assert.Single(layout.Groups, group => group.Id == ToolbarGroupId.Colors);
        ToolbarGroupPlacement capture = Assert.Single(layout.Groups, group => group.Id == ToolbarGroupId.Capture);
        ToolbarGroupPlacement actions = Assert.Single(layout.Groups, group => group.Id == ToolbarGroupId.Actions);
        Assert.Equal(488, colors.WidthDip, 6);
        Assert.Equal(552, capture.WidthDip, 6);
        Assert.Equal(280, actions.WidthDip, 6);

        // 捕获扩展排在工具子组之后：放不下第 1 行右侧时整组换到后续行（不会在工具之间或拆到两行）。
        Assert.True(capture.Row >= 1);

        // 操作组固定在最后一行右侧（当内宽 >= 操作组宽）。
        Assert.Equal(layout.RowCount - 1, actions.Row);
        Assert.Equal(layout.InnerWidthDip, actions.XDip + actions.WidthDip, 6);
        Assert.Equal(layout.RowCount, layout.Groups.Max(group => group.Row) + 1);
        Assert.Equal(layout.RowCount, layout.RowWidthsDip.Count);
        Assert.Equal(ToolbarLayout.ComputeHeightDip(layout.RowCount), layout.HeightDip, 6);
        Assert.Equal(layout.FullContentWidthDip, layout.Groups.Sum(group => group.WidthDip), 6);
        Assert.Equal(layout.FullContentWidthDip, layout.RowWidthsDip.Sum(), 6);
        Assert.All(layout.RowWidthsDip, width => Assert.True(width <= layout.InnerWidthDip + 0.0001));
        Assert.All(layout.RowWidthsDip, width => Assert.True(width > 0));
        for (int row = 0; row < layout.RowCount; row++)
        {
            Assert.Equal(layout.RowWidthsDip[row], layout.Groups.Where(group => group.Row == row).Sum(group => group.WidthDip), 6);
            // 每行内分组水平不重叠（按 X 排序后前一组右边界 <= 后一组左边界）。
            ToolbarGroupPlacement[] ordered = layout.Groups.Where(group => group.Row == row).OrderBy(group => group.XDip).ToArray();
            for (int i = 1; i < ordered.Length; i++)
            {
                Assert.True(ordered[i - 1].XDip + ordered[i - 1].WidthDip <= ordered[i].XDip + 0.001);
            }
        }
    }

    [Fact]
    public void NarrowLabels_1184_And1104_ExpectedRowFallback()
    {
        // 150% 物理 1800 -> 工具栏 1184：内宽 1162、左侧流 882（操作组 280）→ 4 行：
        // 工具部分 792 / 马赛克+捕获扩展 786 / 颜色(488)+线宽(238)=726 / 撤销重做(192)+操作组(280)=472。
        ToolbarWrapResult layout1184 = ToolbarLayout.ComputeLayout(1184, showLabels: true);
        Assert.False(layout1184.IsTwoRowLayout);
        Assert.Equal(4, layout1184.RowCount);
        Assert.Equal(216, layout1184.HeightDip, 6);
        Assert.Equal(0, layout1184.RowOf(ToolbarGroupId.ToolShapes));
        Assert.Equal(1, layout1184.RowOf(ToolbarGroupId.ToolMosaic));
        Assert.Equal(1, layout1184.RowOf(ToolbarGroupId.Capture));
        Assert.Equal(2, layout1184.RowOf(ToolbarGroupId.Colors));
        Assert.Equal(2, layout1184.RowOf(ToolbarGroupId.Widths));
        Assert.Equal(3, layout1184.RowOf(ToolbarGroupId.History));
        Assert.Equal(3, layout1184.RowOf(ToolbarGroupId.Actions));
        Assert.Equal(882, layout1184.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(new[] { 792d, 786d, 726d, 472d }, layout1184.RowWidthsDip.ToArray());

        // 125% 物理 1400 -> 工具栏 1104：内宽 1082、左侧流 802 → 4 行，颜色组仍整组同行。
        ToolbarWrapResult layout1104 = ToolbarLayout.ComputeLayout(1104, showLabels: true);
        Assert.False(layout1104.IsTwoRowLayout);
        Assert.Equal(4, layout1104.RowCount);
        Assert.Equal(216, layout1104.HeightDip, 6);
        Assert.Equal(2, layout1104.RowOf(ToolbarGroupId.Colors));
        Assert.Equal(1, layout1104.RowOf(ToolbarGroupId.Capture));
        Assert.Equal(3, layout1104.RowOf(ToolbarGroupId.History));
        Assert.Equal(3, layout1104.RowOf(ToolbarGroupId.Actions));
        Assert.Equal(802, layout1104.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(488, layout1104.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(new[] { 792d, 786d, 726d, 472d }, layout1104.RowWidthsDip.ToArray());
    }

    [Fact]
    public void TwoRow_Threshold_IsMaxOfBothNaturalRows()
    {
        // 两行自然宽：第一行 1026+552=1578，第二行 918+280=1198；内宽 >= 1578 ⇔ 工具栏宽 >= 1600 时两行锚定。
        ToolbarWrapResult exact = ToolbarLayout.ComputeLayout(1600, showLabels: true);
        Assert.Equal(1578, exact.InnerWidthDip, 6);
        Assert.True(exact.IsTwoRowLayout);
        Assert.Equal(2, exact.RowCount);
        Assert.Equal(1026, exact.GetGroup(ToolbarGroupId.Capture).XDip, 6);

        ToolbarWrapResult below = ToolbarLayout.ComputeLayout(1599, showLabels: true);
        Assert.False(below.IsTwoRowLayout);
        Assert.True(below.RowCount >= 2);
        Assert.Equal(488, below.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(below.InnerWidthDip, below.GetGroup(ToolbarGroupId.Actions).XDip + 280, 6);
    }
}
