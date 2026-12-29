using System.Windows;
using XhaiScreenCapture.Core.Ui;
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
/// v0.8 统一主题消息对话框（风格 A · 精致浅色）：浅蓝渐变底 + 白色圆角卡片 + 蓝青渐变主按钮 + 自绘标题栏，
/// 保留图标徽章、正文 UIA 名称、确定按钮、Esc/Enter/Topmost 与拖动标题栏。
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
        Brush toneBrush;
        Brush softBrush;
        Brush badgeBorderBrush;
        string iconPath;
        switch (kind)
        {
            case AppDialogKind.Error:
                toneBrush = AppTheme.DangerBrush;
                softBrush = AppTheme.DangerSoftBrush;
                badgeBorderBrush = AppTheme.DangerBadgeBorderBrush;
                iconPath = "M9 2.5 A6.5 6.5 0 1 1 8.99 2.5 Z M6.8 6.8 L11.2 11.2 M11.2 6.8 L6.8 11.2";
                break;
            case AppDialogKind.Warning:
                toneBrush = AppTheme.WarningBrush;
                softBrush = AppTheme.WarningSoftBrush;
                badgeBorderBrush = AppTheme.WarningBadgeBorderBrush;
                iconPath = "M9 2.8 L15.8 14.2 H2.2 Z M9 7.2 V10.4 M9 12.2 V12.4";
                break;
            default:
                toneBrush = AppTheme.AccentBrush;
                softBrush = AppTheme.AccentSoftBrush;
                badgeBorderBrush = AppTheme.AccentBadgeBorderBrush;
                iconPath = "M9 2.5 A6.5 6.5 0 1 1 8.99 2.5 Z M9 8.2 V13 M9 5.4 V5.7";
                break;
        }

        var window = new Window
        {
            Title = title,
            Width = 480,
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

        Grid titleBar = Win11Window.CreateTitleBar(window, title, Loc.T("关闭对话框"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var card = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(20, 16, 20, 16),
            Margin = new Thickness(18, 12, 18, 18),
            Effect = AppTheme.DialogShadow,
        };

        var content = new Grid();
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var iconBadge = new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(20),
            Background = softBrush,
            BorderBrush = badgeBorderBrush,
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Top,
            Child = new System.Windows.Controls.Viewbox
            {
                Width = 20,
                Height = 20,
                Child = AppTheme.CreateIcon(iconPath, 18, toneBrush, 1.8),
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
            Margin = new Thickness(0, 18, 0, 0),
        };
        Button okButton = AppTheme.CreateButton(Loc.T("确定"), AppButtonKind.Primary, 92, 36);
        okButton.IsDefault = true;
        okButton.IsCancel = true;
        AutomationProperties.SetName(okButton, Loc.T("确定"));
        okButton.Click += (_, _) => window.Close();
        buttonRow.Children.Add(okButton);
        stack.Children.Add(buttonRow);

        Grid.SetColumn(stack, 1);
        content.Children.Add(stack);
        card.Child = content;
        Grid.SetRow(card, 1);
        layout.Children.Add(card);

        Grid backdrop = AppTheme.CreateStyleABackdrop(layout);
        window.Content = backdrop;
        Win11Window.Prepare(window, backdrop, mica: false, resizeBorderThickness: 0);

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
