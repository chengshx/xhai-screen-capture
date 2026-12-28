using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using XhaiScreenCapture.Core.Branding;

namespace XhaiScreenCapture.App.Ui;

internal enum AppDialogKind
{
    Info,
    Warning,
    Error,
}

/// <summary>
/// v0.7 统一主题消息对话框（Win11 Fluent Mica 窗体 + 自定义标题栏，替代系统 MessageBox，使用当前界面字体与主题色）。
/// </summary>
internal static class AppDialog
{
    public static void Show(string message, string? title = null, AppDialogKind kind = AppDialogKind.Info, Window? owner = null)
    {
        Window dialog = Build(message, string.IsNullOrWhiteSpace(title) ? AppBrand.Name : title!, kind);
        if (owner is not null && owner.IsVisible)
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        dialog.ShowDialog();
    }

    private static Window Build(string message, string title, AppDialogKind kind)
    {
        Color toneColor;
        Color softColor;
        string iconPath;
        switch (kind)
        {
            case AppDialogKind.Error:
                toneColor = AppTheme.DangerColor;
                softColor = AppTheme.DangerSoftColor;
                iconPath = "M9 2.5 A6.5 6.5 0 1 1 8.99 2.5 Z M6.8 6.8 L11.2 11.2 M11.2 6.8 L6.8 11.2";
                break;
            case AppDialogKind.Warning:
                toneColor = AppTheme.WarningColor;
                softColor = AppTheme.WarningSoftColor;
                iconPath = "M9 2.8 L15.8 14.2 H2.2 Z M9 7.2 V10.4 M9 12.2 V12.4";
                break;
            default:
                toneColor = AppTheme.AccentColor;
                softColor = AppTheme.AccentSoftColor;
                iconPath = "M9 2.5 A6.5 6.5 0 1 1 8.99 2.5 Z M9 8.2 V13 M9 5.4 V5.7";
                break;
        }

        var window = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            Topmost = true,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            Foreground = AppTheme.TextBrush,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };
        window.Icon = AppIcon.Get(32);

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        Grid titleBar = Win11Window.CreateTitleBar(window, title, "关闭对话框");
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var content = new Grid { Margin = new Thickness(22, 8, 22, 18) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var iconBadge = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(19),
            Background = AppTheme.FrozenBrush(0xFF, softColor),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new Viewbox
            {
                Width = 20,
                Height = 20,
                Child = AppTheme.CreateIcon(iconPath, 18, AppTheme.FrozenBrush(0xFF, toneColor), 1.8),
            },
        };
        Grid.SetColumn(iconBadge, 0);
        content.Children.Add(iconBadge);

        var stack = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
        var messageText = new TextBlock
        {
            Text = message,
            FontFamily = AppTheme.FontFamily,
            FontSize = 13.5,
            Foreground = AppTheme.TextBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 22,
            VerticalAlignment = VerticalAlignment.Top,
        };
        AutomationProperties.SetName(messageText, message);
        stack.Children.Add(messageText);

        var buttonRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0),
        };
        Button okButton = AppTheme.CreateButton("确定", AppButtonKind.Primary, 92, 34);
        okButton.IsDefault = true;
        okButton.IsCancel = true;
        AutomationProperties.SetName(okButton, "确定");
        okButton.Click += (_, _) => window.Close();
        buttonRow.Children.Add(okButton);
        stack.Children.Add(buttonRow);

        Grid.SetColumn(stack, 1);
        content.Children.Add(stack);
        Grid.SetRow(content, 1);
        layout.Children.Add(content);

        var backdrop = new Border
        {
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            Child = layout,
        };
        window.Content = backdrop;
        Win11Window.Prepare(window, backdrop, mica: true, resizeBorderThickness: 0);

        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                window.Close();
            }
        };
        window.Loaded += (_, _) =>
        {
            okButton.Focus();
            Keyboard.Focus(okButton);
        };
        return window;
    }
}
