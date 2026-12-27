using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

public class ToolbarPlacementTests
{
    private static readonly MonitorInfo Primary100 = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 2560, 1440), new PixelRect(0, 0, 2560, 1392), 96, 96, true);
    private static readonly MonitorInfo Secondary150 = new(@"\\.\DISPLAY2", new PixelRect(2560, 0, 1920, 1080), new PixelRect(2560, 0, 1920, 1040), 144, 144, false);
    private static readonly MonitorInfo Tertiary125 = new(@"\\.\DISPLAY3", new PixelRect(0, 1440, 2560, 1440), new PixelRect(0, 1440, 2560, 1400), 120, 120, false);

    [Fact]
    public void Compute_DefaultPlacesToolbarCenteredBelowSelection()
    {
        var selection = new PixelRect(200, 100, 640, 480);

        ToolbarPlacementResult result = ToolbarPlacement.Compute(selection, Primary100, toolbarWidthDip: 720, toolbarHeightDip: 40);

        Assert.Equal(ToolbarDock.Below, result.Dock);
        Assert.Equal(160, result.Left, 6);
        Assert.Equal(588, result.Top, 6); // 580 (选区底边) + 8 (间距)
    }

    [Fact]
    public void Compute_WhenNoRoomBelow_MovesAbove()
    {
        var selection = new PixelRect(100, 900, 600, 500); // 底边 1400，下方仅剩 40px，不够 8+40+8

        ToolbarPlacementResult result = ToolbarPlacement.Compute(selection, Primary100, 720, 40);

        Assert.Equal(ToolbarDock.Above, result.Dock);
        Assert.Equal(40, result.Left, 6);
        Assert.Equal(852, result.Top, 6); // 900 - 8 - 40
    }

    [Fact]
    public void Compute_WhenNoRoomBelowOrAbove_PlacesInsideSelection()
    {
        var selection = new PixelRect(50, 20, 2400, 1380); // 底边 1400，上方 20px 不够

        ToolbarPlacementResult result = ToolbarPlacement.Compute(selection, Primary100, 720, 40);

        Assert.Equal(ToolbarDock.Inside, result.Dock);
        Assert.Equal(890, result.Left, 6);
        Assert.Equal(1352, result.Top, 6); // 1400 - 8 - 40，贴近选区底部内侧
        Assert.True(result.Top >= 20 + 8);
        Assert.True(result.Top + 40 <= 1440);
    }

    [Fact]
    public void Compute_ClampsHorizontallyAtLeftAndRightEdges()
    {
        ToolbarPlacementResult leftResult = ToolbarPlacement.Compute(new PixelRect(0, 100, 300, 300), Primary100, 720, 40);
        ToolbarPlacementResult rightResult = ToolbarPlacement.Compute(new PixelRect(2300, 100, 260, 300), Primary100, 720, 40);

        Assert.Equal(8, leftResult.Left, 6);
        Assert.Equal(2560 - 720 - 8, rightResult.Left, 6);
        Assert.Equal(ToolbarDock.Below, leftResult.Dock);
        Assert.Equal(ToolbarDock.Below, rightResult.Dock);
    }

    [Fact]
    public void Compute_On150PercentSecondaryMonitor_UsesThatMonitorsScaleAndOffset()
    {
        // 右屏物理区域 x∈[2560,4480)，150% 缩放；物理选区 (2860,150,900,450)。
        var selection = new PixelRect(2860, 150, 900, 450);

        ToolbarPlacementResult result = ToolbarPlacement.Compute(selection, Secondary150, 700, 40);

        Assert.Equal(ToolbarDock.Below, result.Dock);
        // 局部 DIP：left=200, top=100, right=800, bottom=400；工具栏居中 left=(200+800-700)/2=150；top=408。
        Assert.Equal(150, result.Left, 6);
        Assert.Equal(408, result.Top, 6);
    }

    [Fact]
    public void Compute_On150PercentSecondaryMonitor_NearBottomMovesAbove()
    {
        // 局部 DIP 选区：left=200, top=500, right=800, bottom=700（选区物理底部 1050，屏幕 720 DIP 高）。
        var selection = new PixelRect(2860, 750, 900, 300);
        MonitorInfo monitor = Secondary150;

        ToolbarPlacementResult result = ToolbarPlacement.Compute(selection, monitor, 700, 40);

        Assert.Equal(ToolbarDock.Above, result.Dock);
        // top = 500 - 8 - 40 = 452 DIP。
        Assert.Equal(452, result.Top, 6);
    }

    [Fact]
    public void Compute_On125PercentMonitor_ConvertsPhysicalPixelsToDip()
    {
        // 第三屏物理区域 y∈[1440,2880)，125% 缩放（1.25）。
        // 物理选区 (500, 250, 800, 600) 全局 → 局部物理 (500, 1690)，DIP = (400, 200, 640, 480)。
        var selection = new PixelRect(500, 250 + 1440, 800, 600);

        ToolbarPlacementResult result = ToolbarPlacement.Compute(selection, Tertiary125, 700, 40);

        Assert.Equal(ToolbarDock.Below, result.Dock);
        Assert.Equal(370, result.Left, 6); // (400 + 1040 - 700) / 2 = 370
        Assert.Equal(688, result.Top, 6); // 200 + 480 + 8 = 688
    }

    [Fact]
    public void Compute_ToolbarWiderThanMonitor_StaysAtLeftZero()
    {
        var small = new MonitorInfo("SMALL", new PixelRect(0, 0, 800, 600), new PixelRect(0, 0, 800, 600), 96, 96, true);
        var selection = new PixelRect(100, 100, 200, 200);

        ToolbarPlacementResult result = ToolbarPlacement.Compute(selection, small, 900, 40);

        Assert.Equal(0, result.Left, 6);
        Assert.Equal(ToolbarDock.Below, result.Dock);
    }

    [Fact]
    public void Compute_RejectsNonPositiveMonitorScale()
    {
        var bad = new MonitorInfo("BAD", new PixelRect(0, 0, 800, 600), new PixelRect(0, 0, 800, 600), 0, 96, true);

        Assert.Throws<ArgumentException>(() => ToolbarPlacement.Compute(new PixelRect(10, 10, 100, 100), bad, 300, 40));
    }
}
