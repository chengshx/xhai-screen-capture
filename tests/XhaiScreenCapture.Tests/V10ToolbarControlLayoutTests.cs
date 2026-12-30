using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// v0.10–v0.24 真实 ToolbarControl（WPF 布局）回归：不依赖可见桌面，验证默认标签两行按内容收缩到较宽行宽度、
/// 两行均从左到右紧挨排列（组间正常小组间距 + 分隔线，不做两端对齐/均布/右对齐；第二行较短，右侧自然留空）、
/// 5 色同处一行、纯图标单行不变、窄 1184 回退与 29 按钮 UIA 名。
/// </summary>
[Collection("WpfSta")]
public class V10ToolbarControlLayoutTests
{
    private readonly WpfStaFixture _wpf;

    public V10ToolbarControlLayoutTests(WpfStaFixture wpf)
    {
        _wpf = wpf;
    }

    private sealed record ButtonBox(string Name, Rect Bounds);

    private sealed record LayoutSnapshot(
        double Width,
        double Height,
        IReadOnlyList<ButtonBox> Buttons,
        IReadOnlyList<Rect> GroupRects,
        int ColorGroupRowCount,
        int ButtonCount);

    private static LayoutSnapshot MeasureToolbar(bool showLabels, double maxWidth = 1680)
    {
        var toolbar = new ToolbarControl();
        toolbar.SetShowLabels(showLabels);
        toolbar.MaxWidth = maxWidth;
        toolbar.Width = double.NaN;
        toolbar.Height = double.NaN;
        toolbar.Measure(new Size(maxWidth, double.PositiveInfinity));
        Size desired = toolbar.DesiredSize;
        // 复现 OverlayWindow.RepositionToolbar：按 DesiredSize 收缩到实际宽度（标签两行约 1306，图标/窄屏回退=maxWidth）。
        double width = Math.Min(maxWidth, desired.Width);
        double height = desired.Height;
        toolbar.Width = width;
        toolbar.Height = height;
        toolbar.Measure(new Size(width, double.PositiveInfinity));
        toolbar.Arrange(new Rect(0, 0, width, height));
        toolbar.UpdateLayout();

        var buttons = new List<ButtonBox>();
        CollectButtons(toolbar, toolbar, buttons);
        IReadOnlyList<Rect> groups = CollectGroupRects(toolbar, toolbar);
        double[] colorTops = buttons
            .Where(button => button.Name.StartsWith("颜色 ", StringComparison.Ordinal))
            .Select(button => Math.Round(button.Bounds.Top, 1))
            .Distinct()
            .ToArray();
        return new LayoutSnapshot(width, height, buttons, groups, colorTops.Length, buttons.Count);
    }

    private static IReadOnlyList<Rect> CollectGroupRects(DependencyObject root, Visual visualRoot)
    {
        DependencyObject? panel = FindVisualByTypeName(root, "ToolbarPanel");
        if (panel is null)
        {
            return Array.Empty<Rect>();
        }

        int count = VisualTreeHelper.GetChildrenCount(panel);
        var rects = new Rect[count];
        for (int i = 0; i < count; i++)
        {
            var child = (FrameworkElement)VisualTreeHelper.GetChild(panel, i);
            Point origin = child.TransformToAncestor(visualRoot).Transform(new Point(0, 0));
            rects[i] = new Rect(origin, new Size(child.ActualWidth, child.ActualHeight));
        }

        return rects;
    }

    private static DependencyObject? FindVisualByTypeName(DependencyObject node, string typeName)
    {
        if (node.GetType().Name == typeName)
        {
            return node;
        }

        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int i = 0; i < count; i++)
        {
            DependencyObject? found = FindVisualByTypeName(VisualTreeHelper.GetChild(node, i), typeName);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static void CollectButtons(DependencyObject node, Visual root, List<ButtonBox> output)
    {
        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(node, i);
            if (child is Button button && !string.IsNullOrEmpty(AutomationProperties.GetName(button)))
            {
                Point origin = button.TransformToAncestor(root).Transform(new Point(0, 0));
                output.Add(new ButtonBox(AutomationProperties.GetName(button), new Rect(origin, new Size(button.ActualWidth, button.ActualHeight))));
            }

            CollectButtons(child, root, output);
        }
    }

    private static Rect BoundsOf(LayoutSnapshot snapshot, string name) =>
        snapshot.Buttons.Single(button => button.Name == name).Bounds;

    [Fact]
    public void DefaultLabels_At658And860SelectionWidth_ToolbarLayout_ColorsStayOnSameRow_AndMatchesCoreModel()
    {
        LayoutSnapshot snapshot = _wpf.Run(() => MeasureToolbar(showLabels: true, maxWidth: 1680));
        ToolbarWrapResult model = ToolbarLayout.ComputeLayout(1680, showLabels: true);

        // v0.24：共 30 个按钮全部存在（颜色组新增「颜色 自定义」）；两行锚定布局总高 112 DIP（与 Core 模型一致）。
        Assert.Equal(30, snapshot.ButtonCount);
        Assert.Equal(ToolbarLayout.ButtonCount, snapshot.ButtonCount);
        Assert.Equal(model.HeightDip, snapshot.Height, 0.1);
        Assert.Equal(112, snapshot.Height, 0.1);
        // 工具栏宽度按内容收缩（不再固定 1680）：两行时实测 1646 DIP（模型 1600，差异来自实际文本宽度）。
        Assert.True(snapshot.Width < 1680);
        Assert.InRange(snapshot.Width, 1600, 1680);
        Assert.Equal(9, snapshot.GroupRects.Count);

        // 5 种颜色严格同一行（Y 坐标一致），且为第 2 行（模型 Row=1）。
        string[] colorNames = { "颜色 红", "颜色 黄", "颜色 绿", "颜色 蓝", "颜色 白" };
        Rect[] colors = colorNames.Select(name => BoundsOf(snapshot, name)).ToArray();
        Assert.Equal(1, snapshot.ColorGroupRowCount);
        Assert.All(colors, rect => Assert.Equal(colors[0].Top, rect.Top, 1));
        Assert.True(colors[0].Left < colors[1].Left && colors[1].Left < colors[2].Left
            && colors[2].Left < colors[3].Left && colors[3].Left < colors[4].Left);

        double toolRow = BoundsOf(snapshot, "工具 矩形").Top;
        double secondRow = colors[0].Top;
        // 行间距 8 DIP：第二行按钮顶部 = 第一行顶部 + 44（按钮高）+ 8（RowGapDip）。
        Assert.Equal(ToolbarLayout.ButtonHeightDip + ToolbarLayout.RowGapDip, secondRow - toolRow, 1);
        Assert.Equal(52, secondRow - toolRow, 1);
        Assert.True(toolRow >= 8 - 0.5);

        // 工具 11 个按钮全部位于第 1 行（模型 Row=0），四个不可拆子组的相对顺序保持；v0.14 选择工具位于最前。
        string[] toolNames =
        {
            "工具 选择", "工具 矩形", "工具 椭圆", "工具 箭头", "工具 直线",
            "工具 画笔", "工具 高亮",
            "工具 序号", "工具 文字",
            "工具 马赛克", "工具 区域马赛克",
        };
        Rect[] tools = toolNames.Select(name => BoundsOf(snapshot, name)).ToArray();
        Assert.All(tools, rect => Assert.Equal(toolRow, rect.Top, 1));
        Assert.Equal(toolNames.Length, tools.Select(rect => rect.Left).Distinct().Count());
        for (int i = 1; i < tools.Length; i++)
        {
            Assert.True(tools[i].Left > tools[i - 1].Left);
        }

        // v0.24：按钮分组不移动——捕获扩展 5 键（长截图/贴图/提取文字/自动打码/识别二维码）紧接工具组从左到右排列。
        Rect longCapture = BoundsOf(snapshot, "长截图 (L)");
        Rect pin = BoundsOf(snapshot, "贴图 (P)");
        Rect ocr = BoundsOf(snapshot, "提取文字 (O)");
        Rect autoRedact = BoundsOf(snapshot, "自动打码 (M)");
        Rect qr = BoundsOf(snapshot, "识别二维码 (Q)");
        Assert.Equal(toolRow, longCapture.Top, 1);
        Assert.Equal(toolRow, pin.Top, 1);
        Assert.Equal(toolRow, ocr.Top, 1);
        Assert.Equal(toolRow, autoRedact.Top, 1);
        Assert.Equal(toolRow, qr.Top, 1);
        Assert.True(longCapture.Left < pin.Left && pin.Left < ocr.Left && ocr.Left < autoRedact.Left && autoRedact.Left < qr.Left);
        Assert.True(longCapture.Left > tools[^1].Right);
        double toolToCaptureGap = longCapture.Left - tools[^1].Right;
        Assert.InRange(toolToCaptureGap, 12, 24);
        // 第一行较宽，其右边界贴内容右边界（约 11 DIP 内边距）。
        Assert.InRange(snapshot.Width - qr.Right, 10, 16);

        // 分组容器（9 个 StackPanel）布局：第 1 行工具组与捕获扩展组相邻（group[3].Right == group[7].Left）；
        // 第 2 行左侧 3 组从左到右紧挨排列（group[4] 颜色 / [5] 线宽 / [6] 撤销重做），组间距均为 0（分隔线在各组宽度内）；
        // 操作组（group[8] 保存/完成/取消）默认右对齐贴第二行右端（与第一行右端对齐），中间空白保留。
        Rect[] groupRects = snapshot.GroupRects.ToArray();
        Assert.Equal(groupRects[3].Right, groupRects[7].Left, 1);
        Assert.Equal(snapshot.Width - 11, groupRects[7].Right, 1);
        Assert.Equal(11, groupRects[0].Left, 1);
        Assert.Equal(11, groupRects[4].Left, 1);
        Assert.Equal(snapshot.Width - 11, groupRects[8].Right, 1);
        Assert.Equal(groupRects[7].Right, groupRects[8].Right, 1);
        Assert.Equal(groupRects[4].Right, groupRects[5].Left, 1);
        Assert.Equal(groupRects[5].Right, groupRects[6].Left, 1);
        Assert.Equal(secondRow, groupRects[4].Top, 1);
        Assert.Equal(secondRow, groupRects[8].Top, 1);
        // 左侧撤销/重做组与右对齐操作组之间留空约 500 DIP（后续加功能逐步填充）。
        double middleBlank = groupRects[8].Left - groupRects[6].Right;
        Assert.InRange(middleBlank, 300, 700);
        Assert.True(groupRects[8].Left > groupRects[6].Right + 300);

        // 线宽 / 撤销重做位于第 2 行（模型 Row=1），颜色组整组不拆。
        foreach (string name in new[] { "线宽 细", "线宽 中", "线宽 粗", "撤销 (Ctrl+Z)", "重做 (Ctrl+Y)" })
        {
            Assert.Equal(secondRow, BoundsOf(snapshot, name).Top, 1);
        }

        // 保存/完成/取消相邻成组位于第 2 行右下侧（最后一行、更靠右），与第 1 行捕获扩展右对齐，工具栏完整在 1460 内。
        Rect save = BoundsOf(snapshot, "保存 PNG (Ctrl+S)");
        Rect done = BoundsOf(snapshot, "完成并复制到剪贴板 (Enter)");
        Rect cancel = BoundsOf(snapshot, "取消截图 (Esc)");
        Assert.Equal(secondRow, save.Top, 1);
        Assert.Equal(save.Top, done.Top, 1);
        Assert.Equal(save.Top, cancel.Top, 1);
        Assert.True(save.Left < done.Left && done.Left < cancel.Left);
        Rect redo = BoundsOf(snapshot, "重做 (Ctrl+Y)");
        Assert.True(save.Left > redo.Right + 200); // 左侧组与右对齐操作组之间有保留空白
        Assert.True(cancel.Right <= snapshot.Width - 8 + 0.5);
        Assert.InRange(snapshot.Width - cancel.Right, 10, 16); // 操作组贴第二行右端（与第一行右端对齐）
        Assert.True(BoundsOf(snapshot, "工具 矩形").Left >= 8 - 0.5);
        Assert.True(secondRow + 44 <= snapshot.Height - 8 + 0.5);
    }

    [Fact]
    public void DefaultLabels_ShrinksToContent_AndRow2Compact_ActionsRightAligned_MiddleBlank()
    {
        LayoutSnapshot snapshot = _wpf.Run(() => MeasureToolbar(showLabels: true, maxWidth: 1680));
        Assert.Equal(112, snapshot.Height, 0.1);
        Assert.True(snapshot.Width < 1680);

        // 第一行工具与捕获扩展之间只有正常分隔线（按钮间距约 20 DIP），不再有 ~170 DIP 空洞。
        double toolToCapture = BoundsOf(snapshot, "长截图 (L)").Left - BoundsOf(snapshot, "工具 区域马赛克").Right;
        Assert.InRange(toolToCapture, 12, 24);

        // 第二行左侧 3 组从左到右紧挨排列，组间距全部为 0（分隔线包含在组宽内），不再有 space-between 拉伸留白；
        // 操作组默认右对齐贴第二行右端（与第一行右端对齐），左侧组与操作组之间留空约 500 DIP（预期设计）。
        Rect[] groups = snapshot.GroupRects.ToArray();
        Assert.Equal(9, groups.Length);
        double[] gaps =
        {
            groups[5].Left - groups[4].Right,
            groups[6].Left - groups[5].Right,
        };
        Assert.All(gaps, gap => Assert.InRange(gap, -1.01, 1.01));
        Assert.Equal(snapshot.Width - 11, groups[7].Right, 1);
        Assert.Equal(snapshot.Width - 11, groups[8].Right, 1);
        double middleBlank = groups[8].Left - groups[6].Right;
        Assert.InRange(middleBlank, 300, 700);
        Assert.Equal(groups[5].Top, groups[8].Top, 1);
    }

    [Fact]
    public void IconsOnly_At1520_IsSingleRow_WithActionsAtRight_AndMatchesCoreModel()
    {
        LayoutSnapshot snapshot = _wpf.Run(() => MeasureToolbar(showLabels: false, maxWidth: 1680));
        ToolbarWrapResult model = ToolbarLayout.ComputeLayout(1680, showLabels: false);

        Assert.Equal(30, snapshot.ButtonCount);
        Assert.Equal(model.HeightDip, snapshot.Height, 0.1);
        Assert.Equal(60, snapshot.Height, 0.1);
        Assert.Equal(1680, snapshot.Width, 0.5); // v0.17 纯图标单行下限 1680（29 按钮估算 1552）
        Assert.Equal(1, snapshot.ColorGroupRowCount);

        // 纯图标模式全部按钮在同一行，5 色仍同行。
        double rowTop = snapshot.Buttons[0].Bounds.Top;
        Assert.All(snapshot.Buttons, button => Assert.Equal(rowTop, button.Bounds.Top, 1));

        // 操作组仍在最右侧且顺序为 保存 → 完成 → 取消。
        Rect save = BoundsOf(snapshot, "保存 PNG (Ctrl+S)");
        Rect done = BoundsOf(snapshot, "完成并复制到剪贴板 (Enter)");
        Rect cancel = BoundsOf(snapshot, "取消截图 (Esc)");
        Assert.True(save.Left < done.Left && done.Left < cancel.Left);
        Assert.True(save.Left > BoundsOf(snapshot, "识别二维码 (Q)").Right);
        Assert.True(BoundsOf(snapshot, "识别二维码 (Q)").Left > BoundsOf(snapshot, "长截图 (L)").Left);
        Assert.True(BoundsOf(snapshot, "颜色 自定义").Top == rowTop);
        Assert.True(cancel.Right <= 1680 - 8 + 0.5);
        Assert.Equal(snapshot.Buttons.Max(button => button.Bounds.Right), cancel.Right, 1);
    }

    [Fact]
    public void NarrowLabels_At1184_Fallback_WrapsCaptureByGroup_KeepsColorsOnOneRow_AndActionsRight()
    {
        LayoutSnapshot snapshot = _wpf.Run(() => MeasureToolbar(showLabels: true, maxWidth: 1184));
        ToolbarWrapResult model = ToolbarLayout.ComputeLayout(1184, showLabels: true);
        Assert.False(model.IsTwoRowLayout);

        Assert.Equal(30, snapshot.ButtonCount);
        Assert.Equal(1, snapshot.ColorGroupRowCount);
        Assert.Equal(1184, snapshot.Width, 0.5); // 窄宽回退保持最大可用宽，不强求均布
        Assert.Equal(model.HeightDip, snapshot.Height, 0.1);
        Assert.Equal(216, snapshot.Height, 0.1); // 4 行（工具部分 / 马赛克+捕获扩展 / 颜色+线宽 / 撤销重做+操作组）

        // 颜色组（5 色 + 自定义）仍整组同一行。
        string[] colorNames = { "颜色 红", "颜色 黄", "颜色 绿", "颜色 蓝", "颜色 白", "颜色 自定义" };
        Rect[] colors = colorNames.Select(name => BoundsOf(snapshot, name)).ToArray();
        Assert.All(colors, rect => Assert.Equal(colors[0].Top, rect.Top, 1));

        // 捕获扩展组 5 键整组换到第 2 行（不与工具挤在第一行右侧，也不拆开）。
        Rect longCapture = BoundsOf(snapshot, "长截图 (L)");
        Rect pin = BoundsOf(snapshot, "贴图 (P)");
        Rect ocr = BoundsOf(snapshot, "提取文字 (O)");
        Rect autoRedact = BoundsOf(snapshot, "自动打码 (M)");
        Rect qr = BoundsOf(snapshot, "识别二维码 (Q)");
        double toolRow = BoundsOf(snapshot, "工具 矩形").Top;
        Assert.Equal(longCapture.Top, pin.Top, 1);
        Assert.Equal(longCapture.Top, ocr.Top, 1);
        Assert.Equal(longCapture.Top, autoRedact.Top, 1);
        Assert.Equal(longCapture.Top, qr.Top, 1);
        Assert.True(longCapture.Top > toolRow + 20);
        Assert.True(longCapture.Left < pin.Left && pin.Left < ocr.Left && ocr.Left < autoRedact.Left && autoRedact.Left < qr.Left);
        Assert.True(colors[0].Top > longCapture.Top + 20);

        // 保存/完成/取消在最后一行右侧，所有按钮都在工具栏宽度内。
        Rect save = BoundsOf(snapshot, "保存 PNG (Ctrl+S)");
        Rect done = BoundsOf(snapshot, "完成并复制到剪贴板 (Enter)");
        Rect cancel = BoundsOf(snapshot, "取消截图 (Esc)");
        Assert.Equal(save.Top, done.Top, 1);
        Assert.Equal(save.Top, cancel.Top, 1);
        Assert.True(save.Left < done.Left && done.Left < cancel.Left);
        Assert.True(save.Top >= longCapture.Top - 0.5);
        Assert.Equal(save.Top, BoundsOf(snapshot, "重做 (Ctrl+Y)").Top, 1);
        Assert.True(cancel.Right <= 1184 - 8 + 0.5);
        Assert.All(snapshot.Buttons, button =>
        {
            Assert.True(button.Bounds.Left >= 0);
            Assert.True(button.Bounds.Right <= 1184 + 0.5);
        });
    }


}
