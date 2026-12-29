using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// v0.10 真实 ToolbarControl（WPF 布局）回归：不依赖可见桌面，验证外层 WrapPanel 以组为单位换行后
/// 5 色同处一行、工具/颜色/线宽/撤销重做/捕获扩展的行分布、操作组固定右下、纯图标单行与 26 按钮 UIA 名。
/// </summary>
public class V10ToolbarControlLayoutTests
{
    private sealed record ButtonBox(string Name, Rect Bounds);

    private sealed record LayoutSnapshot(
        double Width,
        double Height,
        IReadOnlyList<ButtonBox> Buttons,
        int ColorGroupRowCount,
        int ButtonCount);

    private static T RunSta<T>(Func<T> action)
    {
        T? result = default;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    private static LayoutSnapshot MeasureToolbar(bool showLabels, double maxWidth = 1460)
    {
        var toolbar = new ToolbarControl();
        toolbar.SetShowLabels(showLabels);
        toolbar.MaxWidth = maxWidth;
        toolbar.Width = maxWidth;
        toolbar.Height = double.NaN;
        toolbar.Measure(new Size(maxWidth, double.PositiveInfinity));
        double desiredHeight = toolbar.DesiredSize.Height;
        toolbar.Arrange(new Rect(0, 0, maxWidth, desiredHeight));
        toolbar.UpdateLayout();

        var buttons = new List<ButtonBox>();
        CollectButtons(toolbar, toolbar, buttons);
        double[] colorTops = buttons
            .Where(button => button.Name.StartsWith("颜色 ", StringComparison.Ordinal))
            .Select(button => Math.Round(button.Bounds.Top, 1))
            .Distinct()
            .ToArray();
        return new LayoutSnapshot(maxWidth, desiredHeight, buttons, colorTops.Length, buttons.Count);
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
        LayoutSnapshot snapshot = RunSta(() => MeasureToolbar(showLabels: true, maxWidth: 1460));
        ToolbarWrapResult model = ToolbarLayout.ComputeLayout(1460, showLabels: true);

        // 26 个按钮全部存在，UIA 名称不变。
        Assert.Equal(26, snapshot.ButtonCount);
        Assert.Equal(ToolbarLayout.ButtonCount, snapshot.ButtonCount);
        Assert.Equal(model.HeightDip, snapshot.Height, 0.1);
        Assert.Equal(104, snapshot.Height, 0.1);

        // 5 种颜色严格同一行（Y 坐标一致），且为第 2 行（模型 Row=1）。
        string[] colorNames = { "颜色 红", "颜色 黄", "颜色 绿", "颜色 蓝", "颜色 白" };
        Rect[] colors = colorNames.Select(name => BoundsOf(snapshot, name)).ToArray();
        Assert.Equal(1, snapshot.ColorGroupRowCount);
        Assert.All(colors, rect => Assert.Equal(colors[0].Top, rect.Top, 1));
        Assert.True(colors[0].Left < colors[1].Left && colors[1].Left < colors[2].Left
            && colors[2].Left < colors[3].Left && colors[3].Left < colors[4].Left);

        double toolRow = BoundsOf(snapshot, "工具 矩形").Top;
        double secondRow = colors[0].Top;
        Assert.True(secondRow > toolRow + 20);

        // 工具 10 个按钮全部位于第 1 行（模型 Row=0），四个不可拆子组的相对顺序保持。
        string[] toolNames =
        {
            "工具 矩形", "工具 椭圆", "工具 箭头", "工具 直线",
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

        // 线宽 / 撤销重做 / 捕获扩展同样位于第 2 行（模型 Row=1），颜色组整组不拆。
        foreach (string name in new[] { "线宽 细", "线宽 中", "线宽 粗", "撤销 (Ctrl+Z)", "重做 (Ctrl+Y)", "长截图 (L)", "贴图 (P)", "提取文字 (O)" })
        {
            Assert.Equal(secondRow, BoundsOf(snapshot, name).Top, 1);
        }

        // 保存/完成/取消相邻成组位于右下侧（最后一行、更靠右），工具栏完整在 1460 内。
        Rect save = BoundsOf(snapshot, "保存 PNG (Ctrl+S)");
        Rect done = BoundsOf(snapshot, "完成并复制到剪贴板 (Enter)");
        Rect cancel = BoundsOf(snapshot, "取消截图 (Esc)");
        Assert.Equal(secondRow, save.Top, 1);
        Assert.Equal(save.Top, done.Top, 1);
        Assert.Equal(save.Top, cancel.Top, 1);
        Assert.True(save.Left < done.Left && done.Left < cancel.Left);
        Assert.True(save.Left > BoundsOf(snapshot, "提取文字 (O)").Right);
        Assert.True(cancel.Right <= 1460 - 8 + 0.5);
        Assert.True(BoundsOf(snapshot, "工具 矩形").Left >= 8 - 0.5);
        Assert.True(secondRow + 44 <= snapshot.Height - 8 + 0.5);
    }

    [Fact]
    public void IconsOnly_At1460_IsSingleRow_WithActionsAtRight_AndMatchesCoreModel()
    {
        LayoutSnapshot snapshot = RunSta(() => MeasureToolbar(showLabels: false, maxWidth: 1460));
        ToolbarWrapResult model = ToolbarLayout.ComputeLayout(1460, showLabels: false);

        Assert.Equal(26, snapshot.ButtonCount);
        Assert.Equal(model.HeightDip, snapshot.Height, 0.1);
        Assert.Equal(60, snapshot.Height, 0.1);
        Assert.Equal(1, snapshot.ColorGroupRowCount);

        // 纯图标模式全部按钮在同一行，5 色仍同行。
        double rowTop = snapshot.Buttons[0].Bounds.Top;
        Assert.All(snapshot.Buttons, button => Assert.Equal(rowTop, button.Bounds.Top, 1));

        // 操作组仍在最右侧且顺序为 保存 → 完成 → 取消。
        Rect save = BoundsOf(snapshot, "保存 PNG (Ctrl+S)");
        Rect done = BoundsOf(snapshot, "完成并复制到剪贴板 (Enter)");
        Rect cancel = BoundsOf(snapshot, "取消截图 (Esc)");
        Assert.True(save.Left < done.Left && done.Left < cancel.Left);
        Assert.True(save.Left > BoundsOf(snapshot, "提取文字 (O)").Right);
        Assert.True(cancel.Right <= 1460 - 8 + 0.5);
        Assert.Equal(snapshot.Buttons.Max(button => button.Bounds.Right), cancel.Right, 1);
    }
}
