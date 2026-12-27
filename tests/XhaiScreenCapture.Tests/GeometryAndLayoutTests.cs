using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Tests;

public class PixelRectTests
{
    [Fact]
    public void FromPoints_NormalizesReverseDrag()
    {
        var rect = PixelRect.FromPoints(new PixelPoint(900, 500), new PixelPoint(300, 200));

        Assert.Equal(new PixelRect(300, 200, 600, 300), rect);
        Assert.Equal(300, rect.Left);
        Assert.Equal(200, rect.Top);
        Assert.Equal(900, rect.Right);
        Assert.Equal(500, rect.Bottom);
    }

    [Fact]
    public void Contains_UsesHalfOpenBounds()
    {
        var rect = new PixelRect(10, 20, 100, 50);

        Assert.True(rect.Contains(new PixelPoint(10, 20)));
        Assert.True(rect.Contains(new PixelPoint(109, 69)));
        Assert.False(rect.Contains(new PixelPoint(110, 69)));
        Assert.False(rect.Contains(new PixelPoint(10, 70)));
        Assert.True(rect.ContainsInclusive(new PixelPoint(110, 70)));
    }

    [Fact]
    public void Intersect_ReturnsEmptyRectWhenDisjoint()
    {
        var a = new PixelRect(0, 0, 100, 100);
        var b = new PixelRect(200, 200, 50, 50);

        var intersection = a.Intersect(b);

        Assert.True(intersection.IsEmpty);
        Assert.Equal(0, intersection.Width);
        Assert.Equal(0, intersection.Height);
    }

    [Fact]
    public void Intersect_ComputesOverlap()
    {
        var intersection = new PixelRect(0, 0, 100, 100).Intersect(new PixelRect(50, 60, 100, 100));

        Assert.Equal(new PixelRect(50, 60, 50, 40), intersection);
    }

    [Fact]
    public void FromEdges_ClampsNegativeSizeToZero()
    {
        var rect = PixelRect.FromEdges(100, 100, 50, 80);

        Assert.True(rect.IsEmpty);
        Assert.Equal(0, rect.Width);
        Assert.Equal(0, rect.Height);
    }

    [Fact]
    public void TranslateAndInflate_WorkInPhysicalPixels()
    {
        var rect = new PixelRect(10, 20, 30, 40);

        Assert.Equal(new PixelRect(15, 10, 30, 40), rect.Translate(5, -10));
        Assert.Equal(new PixelRect(5, 15, 40, 50), rect.Inflate(5, 5));
    }
}

public class MonitorLayoutTests
{
    // 主屏 2560x1440 @100%，右侧 1920x1080 @150%，左侧 1920x1080 @125%。
    private static readonly MonitorInfo Primary = new(@"\\.\DISPLAY1", new PixelRect(0, 0, 2560, 1440), new PixelRect(0, 0, 2560, 1392), 96, 96, true);
    private static readonly MonitorInfo Right = new(@"\\.\DISPLAY2", new PixelRect(2560, 0, 1920, 1080), new PixelRect(2560, 0, 1920, 1040), 144, 144, false);
    private static readonly MonitorInfo Left = new(@"\\.\DISPLAY3", new PixelRect(-1920, 0, 1920, 1080), new PixelRect(-1920, 0, 1920, 1040), 120, 120, false);

    private static MonitorLayout CreateLayout() => new(new[] { Primary, Right, Left });

    [Fact]
    public void Scale_IsDpiDividedBy96()
    {
        Assert.Equal(1.0, Primary.ScaleX, 6);
        Assert.Equal(1.5, Right.ScaleX, 6);
        Assert.Equal(1.25, Left.ScaleY, 6);
    }

    [Theory]
    [InlineData(100, 100, 0)]
    [InlineData(2559, 1439, 0)]
    [InlineData(2560, 0, 1)]
    [InlineData(4479, 1079, 1)]
    [InlineData(-1, 0, 2)]
    [InlineData(-1920, 500, 2)]
    public void FindMonitorIndex_UsesGlobalPhysicalCoordinates(int x, int y, int expectedIndex)
    {
        MonitorLayout layout = CreateLayout();

        Assert.Equal(expectedIndex, layout.FindMonitorIndex(new PixelPoint(x, y)));
    }

    [Fact]
    public void FindMonitorIndex_WhenPointInGap_PicksNearestMonitor()
    {
        MonitorLayout layout = CreateLayout();

        // (2600, 1200) 位于右屏下方、主屏右侧的空隙：距主屏 40px、距右屏 120px，因此取主屏。
        Assert.Equal(0, layout.FindMonitorIndex(new PixelPoint(2600, 1200)));
        // (-1930, 100) 在左屏左侧 10px，离左屏最近。
        Assert.Equal(2, layout.FindMonitorIndex(new PixelPoint(-1930, 100)));
    }

    [Fact]
    public void LocalGlobalConversion_RoundTripsOnSecondaryMonitors()
    {
        var rightSelection = new PixelRect(2600, 100, 640, 480);

        PixelRect local = MonitorLayout.ToLocal(Right, rightSelection);
        Assert.Equal(new PixelRect(40, 100, 640, 480), local);
        Assert.Equal(rightSelection, MonitorLayout.ToGlobal(Right, local));

        var leftPoint = new PixelPoint(-1820, 300);
        PixelPoint leftLocal = MonitorLayout.ToLocal(Left, leftPoint);
        Assert.Equal(new PixelPoint(100, 300), leftLocal);
        Assert.Equal(leftPoint, MonitorLayout.ToGlobal(Left, leftLocal));
    }

    [Fact]
    public void ClampToMonitor_RestrictsWindowSpanningTwoScreens()
    {
        // 一个横跨主屏与右屏的窗口。
        var spanning = new PixelRect(2000, 100, 1200, 800);

        Assert.Equal(new PixelRect(2000, 100, 560, 800), MonitorLayout.ClampToMonitor(Primary, spanning));
        Assert.Equal(new PixelRect(2560, 100, 640, 800), MonitorLayout.ClampToMonitor(Right, spanning));
    }

    [Fact]
    public void ClampPoint_RespectsInclusiveAndExclusiveBoundaries()
    {
        Assert.Equal(new PixelPoint(2560, 0), MonitorLayout.ClampPointInclusive(Primary, new PixelPoint(9999, -99)));
        Assert.Equal(new PixelPoint(2559, 0), MonitorLayout.ClampPointExclusive(Primary, new PixelPoint(9999, -99)));
        Assert.Equal(new PixelPoint(-1920, 1080), MonitorLayout.ClampPointInclusive(Left, new PixelPoint(-9999, 9999)));
        Assert.Equal(new PixelPoint(-1920, 1079), MonitorLayout.ClampPointExclusive(Left, new PixelPoint(-9999, 9999)));
    }

    [Fact]
    public void Constructor_RejectsEmptyMonitorList()
    {
        Assert.Throws<ArgumentException>(() => new MonitorLayout(Array.Empty<MonitorInfo>()));
    }
}
