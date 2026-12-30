using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

public class V10ToolbarGroupLayoutTests
{
    [Fact]
    public void GroupSpecs_CoverAllButtonsAndSeparators_WithUniqueIdsAndKeys()
    {
        Assert.Equal(8, ToolbarLayout.MainGroups.Count);
        Assert.Equal(ToolbarGroupId.Actions, ToolbarLayout.ActionGroup.Id);

        ToolbarGroupSpec[] all = ToolbarLayout.MainGroups.Append(ToolbarLayout.ActionGroup).ToArray();
        Assert.Equal(9, all.Length);
        Assert.Equal(9, all.Select(group => group.Id).Distinct().Count());
        Assert.Equal(9, all.Select(group => group.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(ToolbarLayout.ButtonCount, all.Sum(group => group.ButtonCount));
        Assert.Equal(ToolbarLayout.SeparatorCount, all.Count(group => group.HasSeparator));
        Assert.Equal(ToolbarLayout.MainLabelCharsTotal, ToolbarLayout.MainGroups.Sum(group => group.LabelChars));
        Assert.Equal(6, ToolbarLayout.ActionGroup.LabelChars);
        Assert.Equal(ToolbarLayout.GroupedLabelCharsTotal, all.Sum(group => group.LabelChars));
        Assert.Equal(64, ToolbarLayout.GroupedLabelCharsTotal);

        // 颜色组（v0.24）：5 色（红/黄/绿/蓝/白）+ 自定义 = 6 按钮（标签字符 5 + 3 = 8），整组不可拆。
        ToolbarGroupSpec colors = ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.Colors);
        Assert.Equal(6, colors.ButtonCount);
        Assert.Equal(8, colors.LabelChars);
        Assert.True(colors.HasSeparator);

        // 工具子组：v0.14 形状 5（选择/矩形/椭圆/箭头/直线）、画笔高亮 2、序号文字 2、马赛克/区域马赛克 2。
        Assert.Equal(5, ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.ToolShapes).ButtonCount);
        Assert.Equal(2, ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.ToolBrush).ButtonCount);
        Assert.Equal(2, ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.ToolText).ButtonCount);
        Assert.Equal(2, ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.ToolMosaic).ButtonCount);
        Assert.True(ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.ToolMosaic).HasSeparator);
        // 捕获扩展 5 键（长截图/贴图/提取文字/自动打码/识别二维码）保持整组不拆（v0.24 不移动按钮）。
        ToolbarGroupSpec capture = ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.Capture);
        Assert.Equal(5, capture.ButtonCount);
        Assert.Equal(18, capture.LabelChars);
        Assert.False(capture.HasSeparator);
    }

    [Fact]
    public void GroupWidths_AtLabelsAndIcons_MatchExpectedSlots()
    {
        // 标签模式：每按钮 60（图标 26 + 标签间距 7 + 内边距 10/13 + 外边距 4）+ 每字 14；分隔线 16。
        double LabelWidth(ToolbarGroupId id) =>
            ToolbarLayout.GroupWidthDip(ToolbarLayout.MainGroups.Single(group => group.Id == id), showLabels: true);

        Assert.Equal(440, LabelWidth(ToolbarGroupId.ToolShapes), 6);   // 5*60 + 10*14
        Assert.Equal(176, LabelWidth(ToolbarGroupId.ToolBrush), 6);    // 2*60 + 4*14
        Assert.Equal(176, LabelWidth(ToolbarGroupId.ToolText), 6);     // 2*60 + 4*14
        Assert.Equal(234, LabelWidth(ToolbarGroupId.ToolMosaic), 6);   // 2*60 + 7*14 + 16
        Assert.Equal(488, LabelWidth(ToolbarGroupId.Colors), 6);       // v0.24 6*60 + 8*14 + 16
        Assert.Equal(238, LabelWidth(ToolbarGroupId.Widths), 6);       // 3*60 + 3*14 + 16
        Assert.Equal(192, LabelWidth(ToolbarGroupId.History), 6);      // 2*60 + 4*14 + 16
        Assert.Equal(552, LabelWidth(ToolbarGroupId.Capture), 6);      // 5*60 + 18*14
        Assert.Equal(280, ToolbarLayout.GroupWidthDip(ToolbarLayout.ActionGroup, showLabels: true), 6); // 3*60 + 6*14 + 16

        Assert.Equal(60, ToolbarLayout.ButtonSlotWidthDip(showLabels: true), 6);
        Assert.Equal(50, ToolbarLayout.ButtonSlotWidthDip(showLabels: false), 6);
        Assert.Equal(16, ToolbarLayout.SeparatorSlotWidthDip, 6);

        // 纯图标模式：每按钮 50，不计标签宽度。
        double IconWidth(ToolbarGroupId id) =>
            ToolbarLayout.GroupWidthDip(ToolbarLayout.MainGroups.Single(group => group.Id == id), showLabels: false);
        Assert.Equal(250, IconWidth(ToolbarGroupId.ToolShapes), 6);
        Assert.Equal(100, IconWidth(ToolbarGroupId.ToolBrush), 6);
        Assert.Equal(100, IconWidth(ToolbarGroupId.ToolText), 6);
        Assert.Equal(116, IconWidth(ToolbarGroupId.ToolMosaic), 6);
        Assert.Equal(316, IconWidth(ToolbarGroupId.Colors), 6);        // v0.24 6*50 + 16
        Assert.Equal(166, IconWidth(ToolbarGroupId.Widths), 6);
        Assert.Equal(116, IconWidth(ToolbarGroupId.History), 6);
        Assert.Equal(250, IconWidth(ToolbarGroupId.Capture), 6);
        Assert.Equal(166, ToolbarLayout.GroupWidthDip(ToolbarLayout.ActionGroup, showLabels: false), 6);

        // 分组求和：标签模式 2696（61 字），纯图标 1552（与既有单行估算一致）。
        Assert.Equal(2798, ToolbarLayout.EstimatedGroupedWidthDip(showLabels: true), 6);
        Assert.Equal(1602, ToolbarLayout.EstimatedGroupedWidthDip(showLabels: false), 6);
        Assert.Equal(ToolbarLayout.EstimatedIconsOnlyWidthDip, ToolbarLayout.EstimatedGroupedWidthDip(showLabels: false), 6);
        Assert.Equal(2496, ToolbarLayout.MainGroups.Sum(group => ToolbarLayout.GroupWidthDip(group, true)), 6);
        Assert.Equal(1414, ToolbarLayout.MainGroups.Sum(group => ToolbarLayout.GroupWidthDip(group, false)), 6);
    }

    [Theory]
    [InlineData(658)]
    [InlineData(860)]
    public void Layout_At658And860Selections_DefaultLabels_ColorsStayOnOneRow(double selectionWidthDip)
    {
        double maxWidth = ToolbarLayout.ComputeMaxWidth(2560, selectionWidthDip);
        Assert.Equal(1680, maxWidth, 6);

        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);
        Assert.Equal(1680, layout.ToolbarMaxWidthDip, 6);
        Assert.Equal(1600, layout.ToolbarWidthDip, 6);     // 按内容收缩：1578 内容（第 1 行较宽）+ 22 边框内边距
        Assert.Equal(1578, layout.InnerWidthDip, 6);       // 第 1 行 1026 工具 + 552 捕获扩展 = 1578
        Assert.Equal(280, layout.ActionsWidthDip, 6);
        Assert.Equal(1578, layout.WrapWidthDip, 6);        // 两行布局内容宽
        Assert.Equal(2496, layout.MainContentWidthDip, 6);
        Assert.Equal(2776, layout.FullContentWidthDip, 6);
        Assert.True(layout.IsTwoRowLayout);

        // 默认标签模式稳定 2 行、行间距 8、总高 112 DIP：第 1 行 11 个工具（1026）+ 捕获扩展（552）= 1578，
        // 第 2 行 颜色(488) + 线宽(238) + 撤销重做(192) + 操作组(280) = 1198（左侧左对齐紧挨、操作组右对齐）。
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(2, layout.RowWidthsDip.Count);
        Assert.Equal(1578, layout.RowWidthsDip[0], 6);
        Assert.Equal(1198, layout.RowWidthsDip[1], 6);
        Assert.Equal(380, layout.GetGroup(ToolbarGroupId.Actions).XDip - (layout.GetGroup(ToolbarGroupId.History).XDip + layout.GetGroup(ToolbarGroupId.History).WidthDip), 6);
        Assert.All(layout.RowWidthsDip, width => Assert.True(width <= layout.InnerWidthDip));

        // 颜色组（5 色 + 自定义）在同一组、同一行，整组宽度 488 不被拆开；第 1 行左侧工具 + 捕获扩展，第 2 行颜色/线宽/撤销重做 + 右侧操作组。
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Colors));
        Assert.Equal(488, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Widths));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.History));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Actions));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.Capture));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolShapes));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolBrush));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolText));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolMosaic));
        Assert.Equal(1026, layout.GetGroup(ToolbarGroupId.Capture).XDip, 6);
        Assert.Equal(552, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(layout.InnerWidthDip - 280, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.Widths).XDip - (layout.GetGroup(ToolbarGroupId.Colors).XDip + layout.GetGroup(ToolbarGroupId.Colors).WidthDip), 6);
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.History).XDip - (layout.GetGroup(ToolbarGroupId.Widths).XDip + layout.GetGroup(ToolbarGroupId.Widths).WidthDip), 6);
        Assert.Equal(380, layout.GetGroup(ToolbarGroupId.Actions).XDip - (layout.GetGroup(ToolbarGroupId.History).XDip + layout.GetGroup(ToolbarGroupId.History).WidthDip), 6);

        // 每个分组（8 主分组 + 操作组）恰好出现一次；行宽等于该行分组宽度之和。
        Assert.Equal(ToolbarLayout.MainGroups.Count + 1, layout.Groups.Count);
        Assert.Equal(layout.FullContentWidthDip, layout.Groups.Sum(group => group.WidthDip), 6);
        for (int row = 0; row < layout.RowCount; row++)
        {
            Assert.Equal(layout.RowWidthsDip[row], layout.Groups.Where(group => group.Row == row).Sum(group => group.WidthDip), 6);
        }
    }

    [Fact]
    public void Layout_IconsOnly_At1680_IsSingleRow_WithActionsAtRight()
    {
        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: false);

        Assert.Equal(1680, layout.ToolbarMaxWidthDip, 6);
        Assert.Equal(1658, layout.InnerWidthDip, 6);
        Assert.Equal(166, layout.ActionsWidthDip, 6);
        Assert.Equal(1492, layout.WrapWidthDip, 6);
        Assert.Equal(1414, layout.MainContentWidthDip, 6);
        Assert.Equal(1580, layout.FullContentWidthDip, 6);
        Assert.False(layout.IsTwoRowLayout);

        Assert.Equal(1, layout.RowCount);
        Assert.Equal(60, layout.HeightDip, 6);
        Assert.Single(layout.RowWidthsDip);
        Assert.Equal(1580, layout.RowWidthsDip[0], 6);
        Assert.True(layout.MainContentWidthDip <= layout.WrapWidthDip);
        Assert.All(layout.Groups, group => Assert.Equal(0, group.Row));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.Colors));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.Capture));
        Assert.Equal(316, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(1492, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(1164, layout.GetGroup(ToolbarGroupId.Capture).XDip, 6);

        // 纯图标整行内容 1580 + 22 内边距/边框 = 1602 <= 1680，操作组占右侧 166 后仍在屏内。
        Assert.Equal(ToolbarLayout.EstimatedIconsOnlyWidthDip, layout.FullContentWidthDip + 22, 6);
        Assert.True(layout.FullContentWidthDip <= layout.InnerWidthDip);
    }

    [Theory]
    [InlineData(1680)]
    [InlineData(1400)]
    [InlineData(1300)]
    [InlineData(1200)]
    [InlineData(1184)]
    [InlineData(1104)]
    [InlineData(1050)]
    [InlineData(1000)]
    [InlineData(900)]
    [InlineData(800)]
    [InlineData(700)]
    [InlineData(620)]
    public void Layout_ColorsGroupNeverSplits_AcrossToolbarWidths(double toolbarWidthDip)
    {
        foreach (bool showLabels in new[] { true, false })
        {
            ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(toolbarWidthDip, showLabels);
            double colorWidth = ToolbarLayout.GroupWidthDip(
                ToolbarLayout.MainGroups.Single(group => group.Id == ToolbarGroupId.Colors),
                showLabels);

            // 每个逻辑组（8 主分组 + 操作组）恰好一个 placement（不存在组内拆行）；颜色组整组宽度始终等于 5 色 + 分隔线。
            Assert.Equal(ToolbarLayout.MainGroups.Count + 1, layout.Groups.Count);
            Assert.Equal(ToolbarLayout.MainGroups.Count + 1, layout.Groups.Select(group => group.Id).Distinct().Count());
            ToolbarGroupPlacement colors = Assert.Single(layout.Groups, group => group.Id == ToolbarGroupId.Colors);
            Assert.Equal(colorWidth, colors.WidthDip, 6);
            Assert.InRange(colors.Row, 0, layout.RowCount - 1);
            Assert.True(layout.RowWidthsDip[colors.Row] >= colorWidth - 0.0001);
            Assert.Equal(colors.Row, layout.RowOf(ToolbarGroupId.Colors));

            // 行数、行宽、高度与模型一致；空行不存在；各行内容不超出工具栏内宽。
            Assert.Equal(layout.RowCount, layout.RowWidthsDip.Count);
            Assert.All(layout.RowWidthsDip, width => Assert.True(width > 0));
            Assert.All(layout.RowWidthsDip, width => Assert.True(width <= layout.InnerWidthDip + 0.0001));
            Assert.Equal(ToolbarLayout.ComputeHeightDip(layout.RowCount), layout.HeightDip, 6);
            Assert.Equal(layout.FullContentWidthDip, layout.Groups.Sum(group => group.WidthDip), 6);
            for (int row = 0; row < layout.RowCount; row++)
            {
                Assert.Equal(layout.RowWidthsDip[row], layout.Groups.Where(group => group.Row == row).Sum(group => group.WidthDip), 6);
            }
        }
    }

    [Theory]
    [InlineData(1.0, 2560, 1680, 2, 112, 1, true)]
    [InlineData(1.25, 2560, 1680, 2, 112, 1, true)]
    [InlineData(1.5, 2560, 1680, 2, 112, 1, true)]
    [InlineData(1.5, 1800, 1184, 4, 216, 2, false)]
    [InlineData(1.25, 1400, 1104, 4, 216, 2, false)]
    public void Layout_AtDifferentDpiScales_KeepsColorsGroupOnOneRow_AndComputesHeight(
        double scale, double physicalWidth, double expectedMaxWidth, int expectedRows, double expectedHeight, int expectedColorRow, bool expectedTwoRow)
    {
        double monitorWidthDip = physicalWidth / scale;
        double maxWidth = ToolbarLayout.ComputeMaxWidth(monitorWidthDip, 658);
        Assert.Equal(expectedMaxWidth, maxWidth, 6);

        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(maxWidth, showLabels: true);
        Assert.Equal(expectedMaxWidth, layout.ToolbarMaxWidthDip, 6);
        Assert.Equal(expectedRows, layout.RowCount);
        Assert.Equal(expectedHeight, layout.HeightDip, 6);
        Assert.Equal(expectedHeight, expectedRows * ToolbarLayout.ButtonHeightDip + (expectedRows - 1) * ToolbarLayout.RowGapDip + 16, 6);
        Assert.Equal(expectedTwoRow, layout.IsTwoRowLayout);
        Assert.Equal(expectedColorRow, layout.RowOf(ToolbarGroupId.Colors));
        Assert.Equal(488, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(expectedRows, layout.RowWidthsDip.Count);
        Assert.All(layout.RowWidthsDip, width => Assert.True(width <= layout.InnerWidthDip + 0.0001));
        Assert.Equal(layout.RowCount, layout.Groups.Max(group => group.Row) + 1);
    }

    [Theory]
    [InlineData(1.0, 2560, 1440, 658, 216)]
    [InlineData(1.25, 2560, 1440, 658, 216)]
    [InlineData(1.5, 2560, 1440, 658, 216)]
    [InlineData(1.0, 2560, 1440, 860, 216)]
    public void Placement_WithGroupedLayoutHeight_FitsBelowSelection_On100To150Percent(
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
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Colors));
        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.Capture));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Actions));

        ToolbarPlacementResult placement = ToolbarPlacement.Compute(selection, monitor, maxWidth, layout.HeightDip);
        double monitorWidthDip = monitor.Bounds.Width / monitor.ScaleX;
        double monitorHeightDip = monitor.Bounds.Height / monitor.ScaleY;
        double selectionBottomDip = 300 + selectionHeightDip;

        Assert.Equal(ToolbarDock.Below, placement.Dock);
        Assert.True(placement.Left >= 0);
        Assert.True(placement.Left + maxWidth <= monitorWidthDip + 0.001);
        Assert.True(placement.Top >= selectionBottomDip + ToolbarPlacement.DefaultGapDip);
        Assert.True(placement.Top + layout.HeightDip <= monitorHeightDip - ToolbarPlacement.DefaultEdgeMarginDip + 0.001);
    }
}
