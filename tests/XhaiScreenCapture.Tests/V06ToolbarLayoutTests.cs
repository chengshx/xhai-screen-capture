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
        // 21 个按钮 + 5 个分隔线 + 面板内边距/边框 = 1152 DIP <= 1180 DIP 下限
        Assert.Equal(1152, ToolbarLayout.EstimatedIconsOnlyWidthDip, 6);
        Assert.True(ToolbarLayout.EstimatedIconsOnlyWidthDip <= ToolbarLayout.MaxWidthFloorDip);

        // 典型 658 DIP 宽选区：上限取 1180 下限，单行纯图标放得下
        double maxWidth = ToolbarLayout.ComputeMaxWidth(2560, 658);
        Assert.Equal(1180, maxWidth, 6);
        Assert.True(ToolbarLayout.EstimatedIconsOnlyWidthDip <= maxWidth);
    }

    [Theory]
    [InlineData(2560, 658, 1180)]   // 100% 2560 屏，658 选区 -> 下限 1180
    [InlineData(1920, 300, 1180)]   // 窄选区 -> 下限 1180
    [InlineData(1920, 1500, 1500)]  // 选区宽于下限 -> 跟随选区宽
    [InlineData(1200, 658, 1180)]   // 小屏：可用宽 1184 >= 下限 1180 -> 取 1180
    [InlineData(1100, 658, 1084)]   // 可用宽 1084 < 下限 -> 取 1084（换行）
    [InlineData(100, 50, 200)]      // 极窄屏 -> 最小可用宽 200
    public void ComputeMaxWidth_RespectsFloorSelectionAndScreenAvailability(double monitorWidthDip, double selectionWidthDip, double expected)
    {
        Assert.Equal(expected, ToolbarLayout.ComputeMaxWidth(monitorWidthDip, selectionWidthDip), 6);
    }

    [Fact]
    public void ComputeMaxWidth_NarrowMonitor_IsAlwaysClampedToAvailableWidth()
    {
        // 1100 DIP 可用宽度下上限 1084，小于纯图标单行估算宽度（1152）-> WrapPanel 需要换行
        double narrow = ToolbarLayout.ComputeMaxWidth(1100, 658);
        Assert.Equal(1084, narrow, 6);
        Assert.True(narrow < ToolbarLayout.EstimatedIconsOnlyWidthDip);

        // 小于最小可用宽度时保底 200
        Assert.Equal(200, ToolbarLayout.ComputeMaxWidth(180, 120), 6);
    }

    [Theory]
    [InlineData(1.0, 2560, 658, 1180)]       // 100%
    [InlineData(1.25, 2560, 658, 1180)]      // 125% 物理 2560 -> 2048 DIP
    [InlineData(1.5, 2560, 658, 1180)]       // 150% 物理 2560 -> 1706.67 DIP
    [InlineData(1.5, 2560, 1600, 1600)]      // 150% + 宽选区
    [InlineData(1.5, 1800, 658, 1180)]       // 150% 小屏物理 1800 -> 1200 DIP 可用 1184 >= 下限 1180 -> 1180
    [InlineData(1.25, 1400, 658, 1104)]      // 125% 物理 1400 -> 1120 DIP 可用 1104 < 1180
    public void ComputeMaxWidth_AtDifferentMonitorDpiScales(double scale, double physicalWidth, double selectionDip, double expected)
    {
        double monitorWidthDip = physicalWidth / scale;
        Assert.Equal(expected, ToolbarLayout.ComputeMaxWidth(monitorWidthDip, selectionDip), 6);
    }
}
