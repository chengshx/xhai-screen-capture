using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using XhaiScreenCapture.Core.Branding;

namespace XhaiScreenCapture.App.Ui;

internal enum AppDialogKind
{
    Info,
    Warning,
    Error,
}

/// <summary>统一主题的消息对话框（替代系统 MessageBox，使用当前界面字体与主题色）。</summary>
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
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.Height,
            Width = 450,
            ShowInTaskbar = false,
            Topmost = true,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            FontFamily = AppTheme.FontFamily,
            Foreground = AppTheme.TextBrush,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
        };

        var outer = new Grid { Margin = new Thickness(20) };
        var card = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(24, 22, 24, 20),
            Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 4, Direction = 270, Opacity = 0.18, Color = Colors.Black },
        };

        var stack = new StackPanel();
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var iconBadge = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(19),
            Background = AppTheme.FrozenBrush(0xFF, softColor),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new System.Windows.Controls.Viewbox
            {
                Width = 20,
                Height = 20,
                Child = AppTheme.CreateIcon(iconPath, 18, AppTheme.FrozenBrush(0xFF, toneColor), 1.8),
            },
        };
        Grid.SetColumn(iconBadge, 0);
        header.Children.Add(iconBadge);

        var titleText = new TextBlock
        {
            Text = title,
            FontFamily = AppTheme.FontFamily,
            FontSize = 15.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(titleText, 1);
        header.Children.Add(titleText);
        stack.Children.Add(header);

        var messageText = new TextBlock
        {
            Text = message,
            FontFamily = AppTheme.FontFamily,
            FontSize = 13.5,
            Foreground = AppTheme.TextSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 22,
            Margin = new Thickness(2, 16, 2, 0),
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

        card.Child = stack;
        outer.Children.Add(card);
        window.Content = outer;

        card.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    window.DragMove();
                }
                catch
                {
                    // 忽略拖动失败。
                }
            }
        };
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
