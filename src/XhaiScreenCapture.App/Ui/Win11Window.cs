using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Branding;

namespace XhaiScreenCapture.App.Ui;

/// <summary>
/// Windows 11 Fluent 窗体辅助：
/// - 无旧式系统边框（WindowStyle=None + WindowChrome 自定义标题栏）；
/// - DWM 圆角（DWMWA_WINDOW_CORNER_PREFERENCE=ROUND）；
/// - Mica 主窗口云母背景（DWMWA_SYSTEMBACKDROP_TYPE=DWMSBT_MAINWINDOW + DwmExtendFrameIntoClientArea）；
/// - Win10 或 DWM 属性调用失败时记录日志并回退不透明明亮纯色，不崩溃。
/// </summary>
internal static class Win11Window
{
    public const double TitleBarHeight = 40;

    public static void Prepare(Window window, Border backdropRoot, bool mica = true, double resizeBorderThickness = 0)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(backdropRoot);

        window.WindowStyle = WindowStyle.None;
        window.AllowsTransparency = false;
        window.Background = Brushes.Transparent;
        WindowChrome.SetWindowChrome(window, new WindowChrome
        {
            CaptionHeight = 0,
            ResizeBorderThickness = new Thickness(resizeBorderThickness),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false,
        });

        backdropRoot.Background = AppTheme.WindowBackgroundBrush;
        backdropRoot.SnapsToDevicePixels = true;

        window.SourceInitialized += (_, _) => ApplyDwm(window, backdropRoot, mica);
    }

    private static void ApplyDwm(Window window, Border backdropRoot, bool mica)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        int cornerHr = -1;
        int backdropHr = -1;
        int extendHr = -1;
        int borderHr = -1;
        try
        {
            int corner = NativeMethods.DWMWCP_ROUND;
            cornerHr = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

            // Win11 浅色细描边 #E5E5E5（COLORREF 0x00BBGGRR）。
            int borderColor = 0x00E5E5E5;
            borderHr = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));

            if (mica)
            {
                int backdrop = NativeMethods.DWMSBT_MAINWINDOW;
                backdropHr = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                var margins = new NativeMethods.MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                extendHr = NativeMethods.DwmExtendFrameIntoClientArea(hwnd, ref margins);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("win11-window dwm attribute call failed", ex);
        }

        bool micaApplied = mica && backdropHr == 0;
        backdropRoot.Background = micaApplied ? AppTheme.WindowBackgroundMicaBrush : AppTheme.WindowBackgroundBrush;
        AppLog.Info($"win11-window title=\"{window.Title}\" corner_hr=0x{cornerHr:X8} backdrop_hr=0x{backdropHr:X8} extend_hr=0x{extendHr:X8} border_hr=0x{borderHr:X8} mica={micaApplied}");
    }

    /// <summary>Win11 风格自定义标题栏：左侧应用图标 + 标题（可拖动），右侧关闭按钮（悬停红底白叉）。</summary>
    public static Grid CreateTitleBar(Window window, string title, string closeAutomationName)
    {
        var bar = new Grid
        {
            Height = TitleBarHeight,
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Top,
        };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconHost = new ContentControl
        {
            Margin = new Thickness(14, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false,
            IsTabStop = false,
        };
        Image? iconImage = AppIcon.CreateImage(16);
        if (iconImage is not null)
        {
            iconHost.Content = iconImage;
        }
        else
        {
            var fallback = new Border
            {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(3),
                Background = AppTheme.AccentBrush,
                Child = AppTheme.CreateIcon("M2 4 V2 H4 M8 2 H10 V4 M10 8 V10 H8 M4 10 H2 V8 M2 6 H10", 12, Brushes.White, 1.2),
            };
            iconHost.Content = fallback;
        }

        Grid.SetColumn(iconHost, 0);
        bar.Children.Add(iconHost);

        var titleText = new TextBlock
        {
            Text = title,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 8, 0),
        };
        Grid.SetColumn(titleText, 1);
        bar.Children.Add(titleText);

        Button closeButton = CreateCloseButton(closeAutomationName);
        closeButton.Click += (_, _) => window.Close();
        Grid.SetColumn(closeButton, 2);
        bar.Children.Add(closeButton);

        bar.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed || IsInsideButton(e.OriginalSource as DependencyObject, bar))
            {
                return;
            }

            if (e.ClickCount == 2 && window.ResizeMode == ResizeMode.CanResize)
            {
                window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                return;
            }

            try
            {
                window.DragMove();
            }
            catch
            {
                // 忽略拖动失败（例如窗口尚未激活或点击在按钮上）。
            }
        };

        return bar;
    }

    private static bool IsInsideButton(DependencyObject? source, DependencyObject stopAt)
    {
        DependencyObject? current = source;
        while (current is not null && !ReferenceEquals(current, stopAt))
        {
            if (current is Button)
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    public static Button CreateCloseButton(string automationName)
    {
        var xIcon = AppTheme.CreateIcon("M0 0 L10 10 M10 0 L0 10", 10, AppTheme.TextBrush, 1.25);
        xIcon.HorizontalAlignment = HorizontalAlignment.Center;
        xIcon.VerticalAlignment = VerticalAlignment.Center;
        xIcon.Stretch = Stretch.None;

        var button = new Button
        {
            Width = 46,
            Height = 32,
            Content = xIcon,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = AppTheme.TextBrush,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            Template = CaptionButtonTemplate,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Right,
            SnapsToDevicePixels = true,
        };
        AutomationProperties.SetName(button, automationName);
        button.MouseEnter += (_, _) =>
        {
            button.Foreground = Brushes.White;
            xIcon.Stroke = Brushes.White;
        };
        button.MouseLeave += (_, _) =>
        {
            button.Foreground = AppTheme.TextBrush;
            xIcon.Stroke = AppTheme.TextBrush;
        };
        return button;
    }

    private static readonly ControlTemplate CaptionButtonTemplate = BuildCaptionButtonTemplate();

    private static ControlTemplate BuildCaptionButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(0));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.FrozenBrush(0xFF, 0xC4, 0x2B, 0x1C)) { TargetName = "border" });
        template.Triggers.Add(hover);

        var pressed = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.DangerPressedBrush) { TargetName = "border" });
        template.Triggers.Add(pressed);

        return template;
    }
}
