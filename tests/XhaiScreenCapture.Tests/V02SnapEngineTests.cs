using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

public class SnapTargetSetTests
{
    private static readonly PixelRect Primary = new(0, 0, 2560, 1440);
    private static readonly PixelRect TargetWindow = new(1087, 160, 986, 693); // 右 2073，下 853
    private static readonly PixelRect SmallWindow = new(100, 100, 400, 300);   // 右 500，下 400

    [Fact]
    public void Build_IncludesMonitorEdgesAndWindowEdgesSortedAndMarked()
    {
        SnapTargetSet targets = SnapTargetSet.Build(Primary, new[] { TargetWindow, SmallWindow });

        Assert.Equal(
            new[] { 0, 100, 500, 1087, 2073, 2560 },
            targets.XTargets.Select(t => t.Coordinate).ToArray());
        Assert.Equal(
            new[] { SnapTargetKind.MonitorEdge, SnapTargetKind.WindowEdge, SnapTargetKind.WindowEdge, SnapTargetKind.WindowEdge, SnapTargetKind.WindowEdge, SnapTargetKind.MonitorEdge },
            targets.XTargets.Select(t => t.Kind).ToArray());

        Assert.Equal(
            new[] { 0, 100, 160, 400, 853, 1440 },
            targets.YTargets.Select(t => t.Coordinate).ToArray());
        Assert.Equal(SnapTargetKind.MonitorEdge, targets.YTargets[0].Kind);
        Assert.Equal(SnapTargetKind.MonitorEdge, targets.YTargets[^1].Kind);
        Assert.All(targets.YTargets.Skip(1).Take(targets.YTargets.Count - 2), t => Assert.Equal(SnapTargetKind.WindowEdge, t.Kind));
    }

    [Fact]
    public void Build_ClipsWindowsToMonitor_MergesDuplicates_AndIgnoresOtherMonitors()
    {
        PixelRect spanning = new(2400, 500, 600, 300);     // 跨主屏右边界 → 裁剪为 (2400,500,160,300)
        PixelRect touchingLeftEdge = new(0, 200, 300, 100); // 左边与显示器左边界重合
        PixelRect otherMonitor = new(3000, 100, 500, 400);  // 完全在右屏，应忽略
        PixelRect duplicate = SmallWindow;

        SnapTargetSet targets = SnapTargetSet.Build(Primary, new[] { TargetWindow, SmallWindow, spanning, touchingLeftEdge, otherMonitor, duplicate });

        Assert.Equal(new[] { 0, 100, 300, 500, 1087, 2073, 2400, 2560 }, targets.XTargets.Select(t => t.Coordinate).ToArray());
        Assert.Equal(new[] { 0, 100, 160, 200, 300, 400, 500, 800, 853, 1440 }, targets.YTargets.Select(t => t.Coordinate).ToArray());

        // 公共边界合并为一条，并优先标记为显示器边界。
        SnapTarget xLeft = targets.XTargets.Single(t => t.Coordinate == 0);
        SnapTarget xRight = targets.XTargets.Single(t => t.Coordinate == 2560);
        Assert.Equal(SnapTargetKind.MonitorEdge, xLeft.Kind);
        Assert.Equal(SnapTargetKind.MonitorEdge, xRight.Kind);
        SnapTarget crossing = targets.XTargets.Single(t => t.Coordinate == 2400);
        Assert.Equal(SnapTargetKind.WindowEdge, crossing.Kind);
    }

    [Fact]
    public void Build_OnSecondaryMonitor_UsesGlobalCoordinatesOfThatMonitor()
    {
        // 右屏物理区域 x∈[2560,4480)，y∈[0,1080)。
        var right = new PixelRect(2560, 0, 1920, 1080);
        PixelRect leftOnly = new(0, 0, 2560, 1440);        // 完全在左屏 → 忽略
        PixelRect spanning = new(2400, 100, 600, 300);     // 裁剪为 (2560,100,440,300) → X 右边界 3000

        SnapTargetSet targets = SnapTargetSet.Build(right, new[] { leftOnly, spanning });

        Assert.Equal(new[] { 2560, 3000, 4480 }, targets.XTargets.Select(t => t.Coordinate).ToArray());
        Assert.Equal(new[] { 0, 100, 400, 1080 }, targets.YTargets.Select(t => t.Coordinate).ToArray());
        Assert.Equal(SnapTargetKind.MonitorEdge, targets.XTargets[0].Kind); // 2560 同时是窗口左边，合并后保留显示器边界
        Assert.Equal(SnapTargetKind.WindowEdge, targets.XTargets[1].Kind);
        Assert.Equal(SnapTargetKind.MonitorEdge, targets.XTargets[2].Kind);
    }

    [Fact]
    public void Build_AllowsNullWindows_AndRejectsEmptyMonitor()
    {
        SnapTargetSet targets = SnapTargetSet.Build(Primary, null);

        Assert.Equal(new[] { 0, 2560 }, targets.XTargets.Select(t => t.Coordinate).ToArray());
        Assert.Equal(new[] { 0, 1440 }, targets.YTargets.Select(t => t.Coordinate).ToArray());
        Assert.Throws<ArgumentException>(() => SnapTargetSet.Build(new PixelRect(0, 0, 0, 0), null));
    }
}

public class SnapDragTests
{
    private static readonly PixelRect Primary = new(0, 0, 2560, 1440);
    private static readonly PixelRect TargetWindow = new(1087, 160, 986, 693); // 右 2073，下 853
    private static readonly PixelRect SmallWindow = new(100, 100, 400, 300);   // 右 500，下 400
    private static readonly SnapTargetSet Targets = SnapTargetSet.Build(Primary, new[] { TargetWindow, SmallWindow });

    [Fact]
    public void SnapDragCorner_SnapsBothMovingEdgesToWindowFrame()
    {
        // 右下拖拽：current (2078,855) 距测试窗口右边 2073 为 5px、底边 853 为 2px。
        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(50, 50), new PixelPoint(2078, 855), Primary, Targets, thresholdPx: 8);

        Assert.True(outcome.HasSnap);
        Assert.Equal(new PixelPoint(2073, 853), outcome.Point);
        Assert.Equal(new SnapGuide(0, 2073, SnapTargetKind.WindowEdge, 5), outcome.X);
        Assert.Equal(new SnapGuide(1, 853, SnapTargetKind.WindowEdge, 2), outcome.Y);
    }

    [Theory]
    [InlineData(2081, 8, 2073, true)]  // 距离正好等于阈值 → 吸附
    [InlineData(2082, 8, 2082, false)] // 超过阈值 1px → 不吸附
    [InlineData(2077, 4, 2073, true)]
    [InlineData(2078, 4, 2078, false)]
    [InlineData(2074, 1, 2073, true)]
    [InlineData(2075, 1, 2075, false)]
    public void SnapDragCorner_HonorsConfigurableThreshold(int currentX, int threshold, int expectedX, bool expectSnap)
    {
        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(50, 50), new PixelPoint(currentX, 50), Primary, Targets, thresholdPx: threshold);

        Assert.Equal(expectedX, outcome.Point.X);
        Assert.Equal(expectSnap, outcome.X is not null);
        Assert.Null(outcome.Y); // 纯水平拖拽不产生 Y 吸附
        if (expectSnap)
        {
            Assert.Equal(0, outcome.X!.Value.Axis);
            Assert.Equal(SnapTargetKind.WindowEdge, outcome.X.Value.Kind);
            Assert.Equal(Math.Abs(expectedX - currentX), outcome.X.Value.Distance);
        }
    }

    [Fact]
    public void SnapDragCorner_SnapsToMonitorEdges()
    {
        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(500, 500), new PixelPoint(2556, 1437), Primary, Targets);

        Assert.Equal(new PixelPoint(2560, 1440), outcome.Point);
        Assert.Equal(new SnapGuide(0, 2560, SnapTargetKind.MonitorEdge, 4), outcome.X);
        Assert.Equal(new SnapGuide(1, 1440, SnapTargetKind.MonitorEdge, 3), outcome.Y);
    }

    [Fact]
    public void SnapDragCorner_NegativeDirectionSnapsToLeftAndTopEdges()
    {
        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(300, 300), new PixelPoint(4, 6), Primary, Targets);

        Assert.Equal(new PixelPoint(0, 0), outcome.Point);
        Assert.Equal(new SnapGuide(0, 0, SnapTargetKind.MonitorEdge, 4), outcome.X);
        Assert.Equal(new SnapGuide(1, 0, SnapTargetKind.MonitorEdge, 6), outcome.Y);
    }

    [Fact]
    public void SnapDragCorner_ChoosesNearestCandidate()
    {
        // x=504 距窗口右边 500 为 4px（距 1087 很远）；y=403 距窗口底边 400 为 3px。
        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(50, 50), new PixelPoint(504, 403), Primary, Targets);

        Assert.Equal(new PixelPoint(500, 400), outcome.Point);
        Assert.Equal(SnapTargetKind.WindowEdge, outcome.X!.Value.Kind);
        Assert.Equal(SnapTargetKind.WindowEdge, outcome.Y!.Value.Kind);
    }

    [Fact]
    public void SnapDragCorner_DoesNotSnapAcrossAnchor()
    {
        // 锚点在 (500,500)（正好是 SmallWindow 的右边），向左上拖到 (496,497)：
        // 候选 500 位于锚点另一侧或与锚点重合，不能把选区吸成 0 宽/翻转。
        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(500, 500), new PixelPoint(496, 497), Primary, Targets);

        Assert.Equal(new PixelPoint(496, 497), outcome.Point);
        Assert.False(outcome.HasSnap);

        // 继续向右拖：锚点同坐标的 500 也不应吸附（否则宽度变 0）。
        SnapOutcome rightward = SnapEngine.SnapDragCorner(new PixelPoint(500, 500), new PixelPoint(502, 500), Primary, Targets);
        Assert.Equal(new PixelPoint(502, 500), rightward.Point);
        Assert.False(rightward.HasSnap);
    }

    [Fact]
    public void SnapDragCorner_NegativeDirectionStillSnapsToTargetOnThatSideOfAnchor()
    {
        // 锚点 (504,500) 向左下拖到 (501,500)：目标 500 在锚点左侧且距当前点 1px → 吸附。
        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(504, 500), new PixelPoint(501, 500), Primary, Targets);

        Assert.Equal(new PixelPoint(500, 500), outcome.Point);
        Assert.Equal(new SnapGuide(0, 500, SnapTargetKind.WindowEdge, 1), outcome.X);
    }

    [Fact]
    public void SnapDragCorner_BypassOrDisabled_ReturnsUnsnappedPoint()
    {
        var anchor = new PixelPoint(50, 50);
        var current = new PixelPoint(2078, 855);

        SnapOutcome bypass = SnapEngine.SnapDragCorner(anchor, current, Primary, Targets, thresholdPx: 8, enabled: true, bypass: true);
        Assert.Equal(current, bypass.Point);
        Assert.False(bypass.HasSnap);

        SnapOutcome disabled = SnapEngine.SnapDragCorner(anchor, current, Primary, Targets, thresholdPx: 8, enabled: false, bypass: false);
        Assert.Equal(current, disabled.Point);
        Assert.False(disabled.HasSnap);

        SnapOutcome zeroThreshold = SnapEngine.SnapDragCorner(anchor, current, Primary, Targets, thresholdPx: 0, enabled: true, bypass: false);
        Assert.Equal(current, zeroThreshold.Point);
        Assert.False(zeroThreshold.HasSnap);

        SnapOutcome negativeThreshold = SnapEngine.SnapDragCorner(anchor, current, Primary, Targets, thresholdPx: -3, enabled: true, bypass: false);
        Assert.Equal(current, negativeThreshold.Point);
        Assert.False(negativeThreshold.HasSnap);
    }

    [Fact]
    public void SnapDragCorner_ClampsToMonitorBeforeSnapping()
    {
        SnapOutcome clamped = SnapEngine.SnapDragCorner(new PixelPoint(50, 50), new PixelPoint(3000, 2000), Primary, Targets, enabled: false);
        Assert.Equal(new PixelPoint(2560, 1440), clamped.Point);

        SnapOutcome clampedAndSnapped = SnapEngine.SnapDragCorner(new PixelPoint(50, 50), new PixelPoint(3000, 2000), Primary, Targets);
        Assert.Equal(new PixelPoint(2560, 1440), clampedAndSnapped.Point);
        Assert.Equal(new SnapGuide(0, 2560, SnapTargetKind.MonitorEdge, 0), clampedAndSnapped.X);
        Assert.Equal(new SnapGuide(1, 1440, SnapTargetKind.MonitorEdge, 0), clampedAndSnapped.Y);
    }

    [Fact]
    public void SnapDragCorner_TieAtEqualDistance_PrefersMonitorEdge()
    {
        // 显示器右边界 100(MonitorEdge) 与窗口右边 88(WindowEdge) 距 94 均为 6px。
        var monitor = new PixelRect(0, 0, 100, 100);
        SnapTargetSet targets = SnapTargetSet.Build(monitor, new[] { new PixelRect(78, 10, 10, 10) });

        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(10, 10), new PixelPoint(94, 10), monitor, targets, thresholdPx: 8);

        Assert.Equal(new PixelPoint(100, 10), outcome.Point);
        Assert.Equal(new SnapGuide(0, 100, SnapTargetKind.MonitorEdge, 6), outcome.X);
    }

    [Fact]
    public void SnapDragCorner_TieBetweenWindowEdges_PrefersSmallerCoordinate()
    {
        // 窗口边 90 与 98 距 94 均为 4px，且都不是显示器边界 → 取坐标较小的 90。
        var monitor = new PixelRect(0, 0, 200, 100);
        SnapTargetSet targets = SnapTargetSet.Build(monitor, new[] { new PixelRect(80, 10, 10, 10), new PixelRect(88, 10, 10, 10) });

        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(10, 10), new PixelPoint(94, 10), monitor, targets, thresholdPx: 4);

        Assert.Equal(new PixelPoint(90, 10), outcome.Point);
        Assert.Equal(new SnapGuide(0, 90, SnapTargetKind.WindowEdge, 4), outcome.X);
    }

    [Fact]
    public void SnapDragCorner_OnSecondaryMonitor_WorksInGlobalCoordinates()
    {
        var right = new PixelRect(2560, 0, 1920, 1080);
        SnapTargetSet targets = SnapTargetSet.Build(right, new[] { new PixelRect(2400, 100, 600, 300), new PixelRect(0, 0, 2560, 1440) });

        SnapOutcome outcome = SnapEngine.SnapDragCorner(new PixelPoint(2600, 100), new PixelPoint(3004, 404), right, targets);

        Assert.Equal(new PixelPoint(3000, 400), outcome.Point);
        Assert.Equal(new SnapGuide(0, 3000, SnapTargetKind.WindowEdge, 4), outcome.X);
        Assert.Equal(new SnapGuide(1, 400, SnapTargetKind.WindowEdge, 4), outcome.Y);
    }

    [Theory]
    [InlineData(true, false, 8, true)]
    [InlineData(true, true, 8, false)]
    [InlineData(false, false, 8, false)]
    [InlineData(true, false, 0, false)]
    [InlineData(true, false, -1, false)]
    public void IsActive_CombinesEnabledBypassAndThreshold(bool enabled, bool bypass, int threshold, bool expected)
    {
        Assert.Equal(expected, SnapEngine.IsActive(enabled, bypass, threshold));
    }
}

public class SnapResizeTests
{
    private static readonly PixelRect Primary = new(0, 0, 2560, 1440);
    private static readonly PixelRect TargetWindow = new(1087, 160, 986, 693); // 左 1087，上 160，右 2073，下 853
    private static readonly PixelRect SmallWindow = new(100, 100, 400, 300);
    private static readonly SnapTargetSet Targets = SnapTargetSet.Build(Primary, new[] { TargetWindow, SmallWindow });

    [Fact]
    public void SnapResize_BottomRight_SnapsRightAndBottomEdges()
    {
        // 右边 2070 距窗口右边 2073 为 3px；底边 845 距窗口底边 853 为 8px。
        var proposed = new PixelRect(1500, 300, 570, 545);

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.BottomRight, Primary, Targets);

        Assert.Equal(new PixelRect(1500, 300, 573, 553), outcome.Rect);
        Assert.Equal(new SnapGuide(0, 2073, SnapTargetKind.WindowEdge, 3), outcome.X);
        Assert.Equal(new SnapGuide(1, 853, SnapTargetKind.WindowEdge, 8), outcome.Y);
    }

    [Fact]
    public void SnapResize_RightHandle_OnlySnapsRightEdge()
    {
        var proposed = new PixelRect(1500, 300, 570, 400); // 右边 2070 → 2073

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.Right, Primary, Targets);

        Assert.Equal(new PixelRect(1500, 300, 573, 400), outcome.Rect);
        Assert.Equal(new SnapGuide(0, 2073, SnapTargetKind.WindowEdge, 3), outcome.X);
        Assert.Null(outcome.Y);
    }

    [Fact]
    public void SnapResize_LeftHandle_SnapsLeftEdgeAndKeepsOppositeEdge()
    {
        var proposed = new PixelRect(1084, 500, 500, 300); // 左边 1084 → 1087，右边保持 1584

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.Left, Primary, Targets);

        Assert.Equal(new PixelRect(1087, 500, 497, 300), outcome.Rect);
        Assert.Equal(new SnapGuide(0, 1087, SnapTargetKind.WindowEdge, 3), outcome.X);
        Assert.Null(outcome.Y);
    }

    [Fact]
    public void SnapResize_TopLeft_SnapsLeftAndTopEdges()
    {
        var proposed = new PixelRect(1084, 164, 500, 300); // 左 1084→1087 (3px)，上 164→160 (4px)

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.TopLeft, Primary, Targets);

        Assert.Equal(new PixelRect(1087, 160, 497, 304), outcome.Rect);
        Assert.Equal(new SnapGuide(0, 1087, SnapTargetKind.WindowEdge, 3), outcome.X);
        Assert.Equal(new SnapGuide(1, 160, SnapTargetKind.WindowEdge, 4), outcome.Y);
    }

    [Fact]
    public void SnapResize_TopHandle_OnlySnapsTopEdge()
    {
        var proposed = new PixelRect(1200, 157, 400, 300); // 上 157 → 160

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.Top, Primary, Targets);

        Assert.Equal(new PixelRect(1200, 160, 400, 297), outcome.Rect);
        Assert.Null(outcome.X);
        Assert.Equal(new SnapGuide(1, 160, SnapTargetKind.WindowEdge, 3), outcome.Y);
    }

    [Fact]
    public void SnapResize_BottomHandle_OnlySnapsBottomEdge()
    {
        var proposed = new PixelRect(1200, 500, 400, 350); // 底 850 → 853

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.Bottom, Primary, Targets);

        Assert.Equal(new PixelRect(1200, 500, 400, 353), outcome.Rect);
        Assert.Null(outcome.X);
        Assert.Equal(new SnapGuide(1, 853, SnapTargetKind.WindowEdge, 3), outcome.Y);
    }

    [Fact]
    public void SnapResize_TopRight_SnapsRightAndTopEdges()
    {
        var proposed = new PixelRect(1570, 164, 500, 300); // 右 2070→2073，上 164→160

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.TopRight, Primary, Targets);

        Assert.Equal(new PixelRect(1570, 160, 503, 304), outcome.Rect);
        Assert.Equal(new SnapGuide(0, 2073, SnapTargetKind.WindowEdge, 3), outcome.X);
        Assert.Equal(new SnapGuide(1, 160, SnapTargetKind.WindowEdge, 4), outcome.Y);
    }

    [Fact]
    public void SnapResize_FixedEdgesDoNotSnap()
    {
        // 左下 / 右上等对边即使靠近候选线，只要手柄不移动它就不能被吸附。
        var proposed = new PixelRect(1088, 162, 570, 545); // 左/上靠近目标，但 BottomRight 只移动右/下

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.BottomRight, Primary, Targets);

        Assert.Equal(proposed, outcome.Rect);
        Assert.False(outcome.HasSnap);
    }

    [Fact]
    public void SnapResize_SnapsToMonitorBoundary()
    {
        var proposed = new PixelRect(500, 500, 2057, 700); // 右 2557 → 2560

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.Right, Primary, Targets);

        Assert.Equal(new PixelRect(500, 500, 2060, 700), outcome.Rect);
        Assert.Equal(new SnapGuide(0, 2560, SnapTargetKind.MonitorEdge, 3), outcome.X);
    }

    [Fact]
    public void SnapResize_MinimumSizeIsPreserved()
    {
        // 显示器 500×500，窗口 (104,104,50,50) → X/Y 候选 0, 104, 154, 500。
        // 选区 8×8，Right/Bottom = 111；拖动 TopLeft 时左边最多到 111-8=103，不能吸附到 104（否则宽度 < 8）。
        var monitor = new PixelRect(0, 0, 500, 500);
        SnapTargetSet targets = SnapTargetSet.Build(monitor, new[] { new PixelRect(104, 104, 50, 50) });
        var proposed = new PixelRect(103, 103, 8, 8);

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.TopLeft, monitor, targets);

        Assert.Equal(proposed, outcome.Rect);
        Assert.False(outcome.HasSnap);
    }

    [Fact]
    public void SnapResize_BypassOrDisabledOrNoHandle_ReturnsProposedRect()
    {
        var proposed = new PixelRect(1500, 300, 570, 545);

        ResizeSnapOutcome bypass = SnapEngine.SnapResize(proposed, SelectionHandle.BottomRight, Primary, Targets, thresholdPx: 8, enabled: true, bypass: true);
        Assert.Equal(proposed, bypass.Rect);
        Assert.False(bypass.HasSnap);

        ResizeSnapOutcome disabled = SnapEngine.SnapResize(proposed, SelectionHandle.BottomRight, Primary, Targets, thresholdPx: 8, enabled: false, bypass: false);
        Assert.Equal(proposed, disabled.Rect);
        Assert.False(disabled.HasSnap);

        ResizeSnapOutcome zeroThreshold = SnapEngine.SnapResize(proposed, SelectionHandle.BottomRight, Primary, Targets, thresholdPx: 0);
        Assert.Equal(proposed, zeroThreshold.Rect);
        Assert.False(zeroThreshold.HasSnap);

        ResizeSnapOutcome noneHandle = SnapEngine.SnapResize(proposed, SelectionHandle.None, Primary, Targets);
        Assert.Equal(proposed, noneHandle.Rect);
        Assert.False(noneHandle.HasSnap);
    }

    [Fact]
    public void SnapResize_OutsideThreshold_DoesNotSnap()
    {
        // 右边 2064 距 2073 为 9px > 8；底边 845 仍会吸附（3px），以便单独验证超阈值方向不吸附。
        var proposed = new PixelRect(1500, 300, 564, 545);

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.BottomRight, Primary, Targets);

        Assert.Null(outcome.X);
        Assert.NotNull(outcome.Y);
        Assert.Equal(new PixelRect(1500, 300, 564, 553), outcome.Rect);
    }

    [Fact]
    public void SnapResize_CustomThreshold_AllowsLargerSnapDistance()
    {
        var proposed = new PixelRect(1500, 300, 564, 545); // 右边距 2073 为 9px

        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.Right, Primary, Targets, thresholdPx: 10);

        Assert.Equal(2073, outcome.Rect.Right);
        Assert.Equal(new SnapGuide(0, 2073, SnapTargetKind.WindowEdge, 9), outcome.X);
    }

    [Fact]
    public void SnapResize_OnSecondaryMonitor150Percent_UsesGlobalPhysicalCoordinates()
    {
        // 右屏物理区域 (2560,0,1920,1080)，150% 缩放。吸附阈值始终按物理像素，无需 DPI 换算。
        var right = new PixelRect(2560, 0, 1920, 1080);
        var window = new PixelRect(2600, 100, 1043, 480); // 右 3643，下 580
        SnapTargetSet targets = SnapTargetSet.Build(right, new[] { window, new PixelRect(0, 100, 2560, 480) });

        var proposed = new PixelRect(3000, 100, 640, 480); // 右 3640 → 3643（3px），下 580 → 580（0px）
        ResizeSnapOutcome outcome = SnapEngine.SnapResize(proposed, SelectionHandle.BottomRight, right, targets);

        Assert.Equal(new PixelRect(3000, 100, 643, 480), outcome.Rect);
        Assert.Equal(new SnapGuide(0, 3643, SnapTargetKind.WindowEdge, 3), outcome.X);
        Assert.Equal(new SnapGuide(1, 580, SnapTargetKind.WindowEdge, 0), outcome.Y);
    }
}
