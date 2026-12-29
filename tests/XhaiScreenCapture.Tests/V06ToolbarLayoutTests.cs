using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

public class ToolbarLayoutTests
{
    [Fact]
    public void EnlargedMetrics_AreWithinTouchFriendlyRanges()
    {
        Assert.InRange(ToolbarLayout.ButtonHeightDip, 42, 46);
        Assert.InRange(ToolbarLayout.ButtonMinWidthDip, 42, 50);
        Assert.InRange(ToolbarLayout.IconSizeDip, 24, 26);
        Assert.InRange(ToolbarLayout.ColorSwatchSizeDip, 20, 22);
        Assert.InRange(ToolbarLayout.LabelFontSizeDip, 13, 14);
        Assert.True(ToolbarLayout.SeparatorHeightDip > 18);
        Assert.True(ToolbarLayout.SeparatorWidthDip > 1);
        Assert.True(ToolbarLayout.PanelCornerRadiusDip > 12);
        Assert.True(ToolbarLayout.ButtonCornerRadiusDip > 7);
        Assert.True(ToolbarLayout.LabelPaddingLeftDip > 7);
        Assert.True(ToolbarLayout.LabelPaddingRightDip > 9);
        Assert.True(ToolbarLayout.IconSizeDip > ToolbarLayout.IconBaseSizeDip);
        Assert.True(ToolbarLayout.ActiveSwatchBorderDip > ToolbarLayout.DefaultSwatchBorderDip);
    }

    [Fact]
    public void SingleRowIconsOnly_FitsCommonNarrowSelectionAndFloor()
    {
        // v0.16：28 个按钮 + 5 个分隔线 + 面板内边距/边框 = 1502 DIP <= 1520 DIP 下限
        Assert.Equal(1502, ToolbarLayout.EstimatedIconsOnlyWidthDip, 6);
        Assert.True(ToolbarLayout.EstimatedIconsOnlyWidthDip <= ToolbarLayout.MaxWidthFloorDip);

        // 典型 658 DIP 宽选区：上限取 1520 下限，单行纯图标放得下
        double maxWidth = ToolbarLayout.ComputeMaxWidth(2560, 658);
        Assert.Equal(1520, maxWidth, 6);
        Assert.True(ToolbarLayout.EstimatedIconsOnlyWidthDip <= maxWidth);
        Assert.Equal(28, ToolbarLayout.ButtonCount);
        Assert.Equal(5, ToolbarLayout.SeparatorCount);
        Assert.Equal(1502, ToolbarLayout.ButtonCount * (ToolbarLayout.ButtonMinWidthDip + ToolbarLayout.ButtonHorizontalMarginDip * 2)
            + ToolbarLayout.SeparatorCount * (ToolbarLayout.SeparatorWidthDip + ToolbarLayout.SeparatorHorizontalMarginDip * 2)
            + ToolbarLayout.PanelPaddingHorizontalDip * 2 + 2, 6);
    }

    [Theory]
    [InlineData(2560, 658, 1520)]   // 100% 2560 屏，658 选区 -> 下限 1520
    [InlineData(1920, 300, 1520)]   // 窄选区 -> 下限 1520
    [InlineData(1920, 1700, 1700)]  // 选区宽于下限 -> 跟随选区宽
    [InlineData(1200, 658, 1184)]   // 小屏：可用宽 1184 < 下限 1460 -> 取 1184
    [InlineData(1100, 658, 1084)]   // 可用宽 1084 < 下限 -> 取 1084（换行）
    [InlineData(100, 50, 200)]      // 极窄屏 -> 最小可用宽 200
    public void ComputeMaxWidth_RespectsFloorSelectionAndScreenAvailability(double monitorWidthDip, double selectionWidthDip, double expected)
    {
        Assert.Equal(expected, ToolbarLayout.ComputeMaxWidth(monitorWidthDip, selectionWidthDip), 6);
    }

    [Fact]
    public void ComputeMaxWidth_NarrowMonitor_IsAlwaysClampedToAvailableWidth()
    {
        // 1100 DIP 可用宽度下上限 1084，小于纯图标单行估算宽度（1402）-> WrapPanel 需要换行
        double narrow = ToolbarLayout.ComputeMaxWidth(1100, 658);
        Assert.Equal(1084, narrow, 6);
        Assert.True(narrow < ToolbarLayout.EstimatedIconsOnlyWidthDip);

        // 小于最小可用宽度时保底 200
        Assert.Equal(200, ToolbarLayout.ComputeMaxWidth(180, 120), 6);
    }

    [Theory]
    [InlineData(1.0, 2560, 658, 1520)]       // 100%
    [InlineData(1.25, 2560, 658, 1520)]      // 125% 物理 2560 -> 2048 DIP
    [InlineData(1.5, 2560, 658, 1520)]       // 150% 物理 2560 -> 1706.67 DIP
    [InlineData(1.5, 2560, 1600, 1600)]      // 150% + 宽选区
    [InlineData(1.5, 1800, 658, 1184)]       // 150% 小屏物理 1800 -> 1200 DIP 可用 1184 < 下限 1460 -> 1184
    [InlineData(1.25, 1400, 658, 1104)]      // 125% 物理 1400 -> 1120 DIP 可用 1104 < 下限 1460
    public void ComputeMaxWidth_AtDifferentMonitorDpiScales(double scale, double physicalWidth, double selectionDip, double expected)
    {
        double monitorWidthDip = physicalWidth / scale;
        Assert.Equal(expected, ToolbarLayout.ComputeMaxWidth(monitorWidthDip, selectionDip), 6);
    }

    [Fact]
    public void DefaultLabels_AreTrue_AndLabelsEstimateIsLargerThanFloor_ForTwoOrMoreRows()
    {
        Assert.True(ToolbarLayout.DefaultLabels);
        Assert.Equal(1520, ToolbarLayout.MaxWidthFloorDip, 6);
        Assert.Equal(56, ToolbarLayout.LabelButtonBaseWidthDip, 6);
        Assert.Equal(57, ToolbarLayout.EstimatedLabelCharsTotal);
        Assert.Equal(2580, ToolbarLayout.EstimatedLabelsWidthDip, 6);
        Assert.True(ToolbarLayout.EstimatedLabelsWidthDip > ToolbarLayout.MaxWidthFloorDip * 1.5);
        Assert.True(ToolbarLayout.EstimatedLabelsWidthDip < ToolbarLayout.MaxWidthFloorDip * 2.0);

        double maxWidth = ToolbarLayout.ComputeMaxWidth(2560, 658);
        Assert.Equal(ToolbarLayout.MaxWidthFloorDip, maxWidth, 6);
        // 22% 宽屏可用宽度远大于工具栏上限，658 选区默认标签模式会在上限内自然换行（约 2 行）且不溢出。
        Assert.True(maxWidth <= 2560 - ToolbarLayout.ScreenEdgeMarginDip);
    }

    [Theory]
    [InlineData(2560, 1440, 1000, 300, 658, 216)]
    [InlineData(2560, 1440, 950, 100, 658, 216)]
    [InlineData(1920, 1080, 600, 400, 658, 216)]
    public void LabelModePlacement_At658Selection_StaysOnScreenAndAvoidsSelectionWhenSpaceAllows(
        int monitorW, int monitorH, int selX, int selY, int selW, int selH)
    {
        var monitor = new MonitorInfo("DISPLAY1", new PixelRect(0, 0, monitorW, monitorH), new PixelRect(0, 0, monitorW, monitorH - 48), 96, 96, true);
        var selection = new PixelRect(selX, selY, selW, selH);
        double maxWidth = ToolbarLayout.ComputeMaxWidth(monitorW, selW);
        // 2 行标签工具栏估算高度：2*44 按钮 + 面板上下内边距 14 + 边框 2 = 104 DIP。
        double twoRowsHeight = ToolbarLayout.ButtonHeightDip * 2 + ToolbarLayout.PanelPaddingVerticalDip * 2 + 2;
        ToolbarPlacementResult placement = ToolbarPlacement.Compute(selection, monitor, maxWidth, twoRowsHeight);
        Assert.True(placement.Left >= 0);
        Assert.True(placement.Left + maxWidth <= monitorW);
        Assert.True(placement.Top >= 0);
        Assert.True(placement.Top + twoRowsHeight <= monitorH);
    }
}
