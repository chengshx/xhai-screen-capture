using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using XhaiScreenCapture.App.Ui;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// v0.13 自绘标题栏关闭按钮回归：CreateTitleBar 生成的右上角关闭按钮（34×26，悬停红底/按下样式）
/// 必须绑定 Click → window.Close()，点击后窗口真正关闭；SettingsWindow / OcrResultWindow / AppDialog 共用此标题栏。
/// 所有 WPF 对象在共享 STA Dispatcher 线程（WpfStaFixture）上创建与访问，断言使用普通值。
/// </summary>
[Collection("WpfSta")]
public class V13TitleBarCloseTests
{
    private readonly WpfStaFixture _wpf;

    public V13TitleBarCloseTests(WpfStaFixture wpf)
    {
        _wpf = wpf;
    }

    private sealed record TitleBarInfo(
        string AutomationName,
        double Width,
        double Height,
        bool HandCursor,
        bool HasTemplate,
        bool HitTestVisible,
        bool FocusVisualEmpty,
        int Column,
        bool ParentIsTitleBar);

    private static Button FindCloseButton(Grid titleBar, string automationName)
    {
        foreach (UIElement child in titleBar.Children)
        {
            if (child is Button button && AutomationProperties.GetName(button) == automationName)
            {
                return button;
            }
        }

        throw new InvalidOperationException($"未找到标题栏关闭按钮 {automationName}");
    }

    [Theory]
    [InlineData("关闭设置窗口")]
    [InlineData("关闭 OCR 结果窗口")]
    [InlineData("关闭对话框")]
    public void CreateTitleBar_CloseButton_HasFullHitAreaAndExpectedAutomationName(string closeAutomationName)
    {
        TitleBarInfo info = _wpf.Run(() =>
        {
            var window = new Window { Title = "测试标题", Width = 400, Height = 300, WindowStyle = WindowStyle.None };
            Grid bar = Win11Window.CreateTitleBar(window, "测试标题", closeAutomationName);
            Button button = FindCloseButton(bar, closeAutomationName);
            return new TitleBarInfo(
                AutomationProperties.GetName(button),
                button.Width,
                button.Height,
                button.Cursor == Cursors.Hand,
                button.Template is not null,
                button.IsHitTestVisible,
                button.FocusVisualStyle is null,
                Grid.GetColumn(button),
                ReferenceEquals(button.Parent, bar));
        });

        Assert.Equal(closeAutomationName, info.AutomationName);
        Assert.Equal(34, info.Width);
        Assert.Equal(26, info.Height);
        Assert.True(info.HandCursor);
        Assert.True(info.HasTemplate);
        Assert.True(info.HitTestVisible);
        Assert.True(info.FocusVisualEmpty);
        // 按钮是标题栏第 3 列（右上角）。
        Assert.Equal(2, info.Column);
        Assert.True(info.ParentIsTitleBar);
    }

    [Theory]
    [InlineData("关闭设置窗口")]
    [InlineData("关闭 OCR 结果窗口")]
    [InlineData("关闭对话框")]
    public void CreateTitleBar_CloseButton_Click_ClosesWindowAndRaisesClosed(string closeAutomationName)
    {
        (bool ClosedRaised, bool VisibleAfterClick) result = _wpf.Run(() =>
        {
            bool closedRaised = false;
            bool visibleAfterClick = true;
            var window = new Window
            {
                Title = "标题栏关闭测试",
                Width = 240,
                Height = 120,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                ShowActivated = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -20000,
                Top = -20000,
            };
            Grid bar = Win11Window.CreateTitleBar(window, window.Title, closeAutomationName);
            window.Content = bar;
            window.Closed += (_, _) => closedRaised = true;
            window.Show();
            try
            {
                Button close = FindCloseButton(bar, closeAutomationName);
                // 触发按钮 Click（等价于点击按钮可命中的 34×26 区域），应通过 CreateTitleBar 绑定的 handler 调用 window.Close()。
                close.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                visibleAfterClick = window.IsVisible;
            }
            finally
            {
                if (window.IsVisible)
                {
                    window.Close();
                }
            }

            return (closedRaised, visibleAfterClick);
        });

        Assert.True(result.ClosedRaised);
        Assert.False(result.VisibleAfterClick);
    }
}
