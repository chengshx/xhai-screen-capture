using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

public class SelectionInteractionTests
{
    private static readonly PixelRect Primary = new(0, 0, 2560, 1440);

    [Fact]
    public void NormalizeSelection_ClampsBothPointsToMonitor()
    {
        PixelRect rect = SelectionInteraction.NormalizeSelection(new PixelPoint(900, 500), new PixelPoint(300, 200), Primary);

        Assert.Equal(new PixelRect(300, 200, 600, 300), rect);
    }

    [Fact]
    public void NormalizeSelection_DraggingOutsideMonitor_ClampsToEdges()
    {
        PixelRect rect = SelectionInteraction.NormalizeSelection(new PixelPoint(100, 100), new PixelPoint(9999, -50), Primary);

        Assert.Equal(new PixelRect(100, 0, 2460, 100), rect);
    }

    [Fact]
    public void NormalizeSelection_OnSecondaryMonitorWithOffset_StaysInsideThatMonitor()
    {
        var right = new PixelRect(2560, 0, 1920, 1080);

        PixelRect rect = SelectionInteraction.NormalizeSelection(new PixelPoint(2600, 100), new PixelPoint(3000, 600), right);

        Assert.Equal(new PixelRect(2600, 100, 400, 500), rect);
        Assert.True(right.Contains(new PixelPoint(rect.Left, rect.Top)));
        Assert.True(rect.Right <= right.Right && rect.Bottom <= right.Bottom);
    }

    [Theory]
    [InlineData(100, 100, 102, 103, 4, true)]
    [InlineData(100, 100, 104, 100, 4, false)]
    [InlineData(100, 100, 100, 96, 4, false)]
    public void IsClick_UsesThreshold(int ax, int ay, int cx, int cy, int threshold, bool expected)
    {
        Assert.Equal(expected, SelectionInteraction.IsClick(new PixelPoint(ax, ay), new PixelPoint(cx, cy), threshold));
    }

    [Fact]
    public void HitTestHandle_CornersTakePriorityOverEdges()
    {
        var sel = new PixelRect(100, 100, 400, 300);
        const int tol = 8;

        Assert.Equal(SelectionHandle.TopLeft, SelectionInteraction.HitTestHandle(sel, new PixelPoint(100, 100), tol));
        Assert.Equal(SelectionHandle.TopLeft, SelectionInteraction.HitTestHandle(sel, new PixelPoint(104, 97), tol));
        Assert.Equal(SelectionHandle.TopRight, SelectionInteraction.HitTestHandle(sel, new PixelPoint(500, 100), tol));
        Assert.Equal(SelectionHandle.BottomRight, SelectionInteraction.HitTestHandle(sel, new PixelPoint(500, 400), tol));
        Assert.Equal(SelectionHandle.BottomLeft, SelectionInteraction.HitTestHandle(sel, new PixelPoint(100, 400), tol));
    }

    [Fact]
    public void HitTestHandle_EdgesAndInterior()
    {
        var sel = new PixelRect(100, 100, 400, 300);
        const int tol = 8;

        Assert.Equal(SelectionHandle.Top, SelectionInteraction.HitTestHandle(sel, new PixelPoint(300, 104), tol));
        Assert.Equal(SelectionHandle.Right, SelectionInteraction.HitTestHandle(sel, new PixelPoint(495, 250), tol));
        Assert.Equal(SelectionHandle.Bottom, SelectionInteraction.HitTestHandle(sel, new PixelPoint(300, 400), tol));
        Assert.Equal(SelectionHandle.Left, SelectionInteraction.HitTestHandle(sel, new PixelPoint(100, 250), tol));
        Assert.Equal(SelectionHandle.None, SelectionInteraction.HitTestHandle(sel, new PixelPoint(300, 250), tol));
        Assert.Equal(SelectionHandle.None, SelectionInteraction.HitTestHandle(sel, new PixelPoint(600, 250), tol));
    }

    [Fact]
    public void HitTestHandle_MinimumSizeSelection_StillReachesAllFourCorners()
    {
        // 选区恰好为最小尺寸 8px 且容差 8px 时，四个角都在彼此的容差方块内；
        // 此时应选择离指针最近的角，而不是永远返回左上角。
        var tiny = new PixelRect(100, 100, 8, 8);

        Assert.Equal(SelectionHandle.TopLeft, SelectionInteraction.HitTestHandle(tiny, new PixelPoint(100, 100), 8));
        Assert.Equal(SelectionHandle.TopRight, SelectionInteraction.HitTestHandle(tiny, new PixelPoint(108, 100), 8));
        Assert.Equal(SelectionHandle.BottomRight, SelectionInteraction.HitTestHandle(tiny, new PixelPoint(108, 108), 8));
        Assert.Equal(SelectionHandle.BottomLeft, SelectionInteraction.HitTestHandle(tiny, new PixelPoint(100, 108), 8));
        Assert.Equal(SelectionHandle.BottomRight, SelectionInteraction.HitTestHandle(tiny, new PixelPoint(111, 111), 8));
        Assert.Equal(SelectionHandle.TopRight, SelectionInteraction.HitTestHandle(tiny, new PixelPoint(114, 102), 8));
    }

    [Fact]
    public void Resize_MinimumSizeSelectionFromBottomRight_CanGrow()
    {
        var tiny = new PixelRect(100, 100, 8, 8);

        PixelRect grown = SelectionInteraction.Resize(tiny, SelectionHandle.BottomRight, new PixelPoint(160, 140), Primary);

        Assert.Equal(new PixelRect(100, 100, 60, 40), grown);
    }

    [Fact]
    public void Resize_BottomRight_ExpandsAndClampsToMonitor()
    {
        var sel = new PixelRect(100, 100, 400, 300);

        Assert.Equal(new PixelRect(100, 100, 700, 500), SelectionInteraction.Resize(sel, SelectionHandle.BottomRight, new PixelPoint(800, 600), Primary));
        Assert.Equal(new PixelRect(100, 100, 2460, 1340), SelectionInteraction.Resize(sel, SelectionHandle.BottomRight, new PixelPoint(9999, 9999), Primary));
    }

    [Fact]
    public void Resize_TopLeft_MovesOnlyLeftAndTopEdges()
    {
        var sel = new PixelRect(100, 100, 400, 300);

        PixelRect resized = SelectionInteraction.Resize(sel, SelectionHandle.TopLeft, new PixelPoint(40, 30), Primary);

        Assert.Equal(new PixelRect(40, 30, 460, 370), resized);
    }

    [Fact]
    public void Resize_TopLeft_CannotCrossOppositeCorner()
    {
        var sel = new PixelRect(100, 100, 400, 300);

        PixelRect resized = SelectionInteraction.Resize(sel, SelectionHandle.TopLeft, new PixelPoint(900, 900), Primary);

        Assert.Equal(new PixelRect(492, 392, 8, 8), resized);
        Assert.Equal(SelectionInteraction.MinSelectionSize, resized.Width);
        Assert.Equal(SelectionInteraction.MinSelectionSize, resized.Height);
    }

    [Fact]
    public void Resize_EdgeHandles_OnlyAffectTheirEdge()
    {
        var sel = new PixelRect(100, 100, 400, 300);

        Assert.Equal(new PixelRect(100, 280, 400, 120), SelectionInteraction.Resize(sel, SelectionHandle.Top, new PixelPoint(999, 280), Primary));
        Assert.Equal(new PixelRect(100, 100, 400, 150), SelectionInteraction.Resize(sel, SelectionHandle.Bottom, new PixelPoint(0, 250), Primary));
        Assert.Equal(new PixelRect(60, 100, 440, 300), SelectionInteraction.Resize(sel, SelectionHandle.Left, new PixelPoint(60, 0), Primary));
        Assert.Equal(new PixelRect(100, 100, 420, 300), SelectionInteraction.Resize(sel, SelectionHandle.Right, new PixelPoint(520, 999), Primary));
    }

    [Fact]
    public void Resize_OnSecondaryMonitor_ClampsToThatMonitorBounds()
    {
        var monitor = new PixelRect(2560, 0, 1920, 1080);
        var sel = new PixelRect(2800, 100, 600, 500);

        PixelRect resized = SelectionInteraction.Resize(sel, SelectionHandle.TopLeft, new PixelPoint(0, 0), monitor);

        Assert.Equal(new PixelRect(2560, 0, 840, 600), resized);
        Assert.True(resized.Left >= monitor.Left && resized.Top >= monitor.Top);
    }

    [Fact]
    public void Resize_NoneHandle_ReturnsOriginal()
    {
        var sel = new PixelRect(100, 100, 400, 300);

        Assert.Equal(sel, SelectionInteraction.Resize(sel, SelectionHandle.None, new PixelPoint(0, 0), Primary));
    }

    [Fact]
    public void Move_NudgesByOneOrTenPixelsAndStopsAtScreenEdge()
    {
        var sel = new PixelRect(500, 400, 600, 450);

        Assert.Equal(new PixelRect(501, 400, 600, 450), SelectionInteraction.Move(sel, 1, 0, Primary));
        Assert.Equal(new PixelRect(490, 410, 600, 450), SelectionInteraction.Move(sel, -10, 10, Primary));

        var atEdge = new PixelRect(0, 0, 600, 450);
        Assert.Equal(atEdge, SelectionInteraction.Move(atEdge, -1, -10, Primary));

        var atBottomRight = new PixelRect(1960, 990, 600, 450);
        Assert.Equal(atBottomRight, SelectionInteraction.Move(atBottomRight, 10, 1, Primary));
    }

    [Fact]
    public void Move_KeepsSizeUnchanged()
    {
        var sel = new PixelRect(200, 150, 640, 480);

        PixelRect moved = SelectionInteraction.Move(sel, 10, 0, Primary);

        Assert.Equal(640, moved.Width);
        Assert.Equal(480, moved.Height);
        Assert.Equal(210, moved.X);
    }
}
