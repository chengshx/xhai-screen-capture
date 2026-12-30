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

namespace XhaiScreenCapture.App.Ui;

/// <summary>
/// v0.8 窗体辅助：保留自绘 Win11 风格标题栏（应用图标 + 标题 + 右上关闭按钮）与 DWM 圆角
/// （DWMWA_WINDOW_CORNER_PREFERENCE=ROUND），不再启用 Mica 灰底；窗口内容使用风格 A 的浅蓝渐变背景。
/// Win10 或 DWM 属性失败时只记录日志并保持普通无边框窗体，不崩溃。
/// </summary>
internal static class Win11Window
{
    public const double TitleBarHeight = 38;
    private static readonly List<WeakReference<Window>> OpenWindows = new();

    static Win11Window()
    {
        AppTheme.ThemeChanged += RefreshOpenWindowBorders;
        AppTheme.FontFamilyChanged += RefreshOpenWindowFonts;
    }

    /// <summary>v0.24：返回当前所有已打开窗口快照（供语言即时预览刷新其它窗口）。</summary>
    public static IReadOnlyList<Window> GetOpenWindows()
    {
        var windows = new List<Window>();
        lock (OpenWindows)
        {
            OpenWindows.RemoveAll(item => !item.TryGetTarget(out _));
            foreach (WeakReference<Window> item in OpenWindows)
            {
                if (item.TryGetTarget(out Window? window))
                {
                    windows.Add(window);
                }
            }
        }

        return windows;
    }

    /// <summary>v0.24：界面字体即时预览/还原时刷新所有已打开窗口：窗口自身 + 可视树中显式使用旧字体的控件 + 工具提示。</summary>
    private static void RefreshOpenWindowFonts(FontFamily oldFont, FontFamily newFont)
    {
        foreach (Window window in GetOpenWindows())
        {
            try
            {
                ReapplyFontFamily(window, oldFont, newFont);
            }
            catch (Exception ex)
            {
                AppLog.Error("win11-window font refresh failed", ex);
            }
        }
    }

    private static void ReapplyFontFamily(DependencyObject node, FontFamily oldFont, FontFamily newFont)
    {
        if (node is FrameworkElement element && element.ToolTip is ToolTip tip && FontEquals(tip.FontFamily, oldFont))
        {
            tip.FontFamily = newFont;
        }

        if (node is Control control && FontEquals(control.FontFamily, oldFont))
        {
            control.FontFamily = newFont;
        }
        else if (node is TextBlock textBlock && FontEquals(textBlock.FontFamily, oldFont))
        {
            textBlock.FontFamily = newFont;
        }

        int count;
        try
        {
            count = VisualTreeHelper.GetChildrenCount(node);
        }
        catch
        {
            return;
        }

        for (int i = 0; i < count; i++)
        {
            ReapplyFontFamily(VisualTreeHelper.GetChild(node, i), oldFont, newFont);
        }
    }

    private static bool FontEquals(FontFamily? left, FontFamily? right) =>
        left is not null && right is not null && string.Equals(left.Source, right.Source, StringComparison.OrdinalIgnoreCase);

    public static void Prepare(Window window, FrameworkElement backdropRoot, bool mica = false, double resizeBorderThickness = 0)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(backdropRoot);
        _ = mica;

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

        window.SourceInitialized += (_, _) =>
        {
            Track(window);
            ApplyDwm(window);
        };
        window.Closed += (_, _) => Untrack(window);
    }

    private static void Track(Window window)
    {
        lock (OpenWindows)
        {
            OpenWindows.RemoveAll(item => !item.TryGetTarget(out _));
            if (!OpenWindows.Any(item => item.TryGetTarget(out Window? existing) && ReferenceEquals(existing, window)))
            {
                OpenWindows.Add(new WeakReference<Window>(window));
            }
        }
    }

    private static void Untrack(Window window)
    {
        lock (OpenWindows)
        {
            OpenWindows.RemoveAll(item => !item.TryGetTarget(out Window? existing) || ReferenceEquals(existing, window));
        }
    }

    private static void RefreshOpenWindowBorders()
    {
        List<Window> windows = new();
        lock (OpenWindows)
        {
            OpenWindows.RemoveAll(item => !item.TryGetTarget(out _));
            foreach (WeakReference<Window> item in OpenWindows)
            {
                if (item.TryGetTarget(out Window? window))
                {
                    windows.Add(window);
                }
            }
        }

        foreach (Window window in windows)
        {
            try
            {
                ApplyBorderColor(window);
            }
            catch (Exception ex)
            {
                AppLog.Error("win11-window theme border refresh failed", ex);
            }
        }
    }

    private static void ApplyBorderColor(Window window)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        // v0.20 主题边框色：浅色 #D9E5F5，深色 #2A3A52（COLORREF 0x00BBGGRR）。
        int borderColor = AppTheme.DwmBorderColorRef;
        try
        {
            _ = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
        }
        catch (Exception ex)
        {
            AppLog.Error("win11-window dwm border refresh failed", ex);
        }
    }

    private static void ApplyDwm(Window window)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        int cornerHr = -1;
        int borderHr = -1;
        try
        {
            int corner = NativeMethods.DWMWCP_ROUND;
            cornerHr = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

            // 风格 A 浅色细描边 #D9E5F5 / 深色 #2A3A52（COLORREF 0x00BBGGRR），随主题刷新。
            int borderColor = AppTheme.DwmBorderColorRef;
            borderHr = NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
        }
        catch (Exception ex)
        {
            AppLog.Error("win11-window dwm attribute call failed", ex);
        }

        AppLog.Info($"win11-window title=\"{window.Title}\" corner_hr=0x{cornerHr:X8} border_hr=0x{borderHr:X8} mica=False style=A");
    }

    /// <summary>风格 A 标题栏（38 DIP，白色半透明底 + 细底边）：新应用图标 + 标题，右侧圆角关闭按钮（悬停红底白叉）。</summary>
    public static Grid CreateTitleBar(Window window, string title, string closeAutomationName)
    {
        var bar = new Grid
        {
            Height = TitleBarHeight,
            Background = AppTheme.TitleBarBackgroundBrush,
            VerticalAlignment = VerticalAlignment.Top,
            SnapsToDevicePixels = true,
        };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconHost = new ContentControl
        {
            Margin = new Thickness(13, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false,
            IsTabStop = false,
        };
        Image? iconImage = AppIcon.CreateImage(18);
        if (iconImage is not null)
        {
            iconHost.Content = iconImage;
        }
        else
        {
            var fallback = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(5),
                Background = AppTheme.AccentGradientBrush,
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
            Foreground = AppTheme.TextSecondaryBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 8, 0),
        };
        Grid.SetColumn(titleText, 1);
        bar.Children.Add(titleText);

        Button closeButton = CreateCloseButton(closeAutomationName);

        // v0.13：关闭按钮必须真正关闭窗口（SettingsWindow=取消不写盘、OcrResultWindow=关闭并恢复覆盖层、
        // AppDialog=关闭对话框）；此前只创建按钮未绑定 Click，导致三个窗口右上角 X 点击无反应。
        closeButton.Click += (_, _) => window.Close();
        closeButton.Margin = new Thickness(0, 0, 6, 0);
        Grid.SetColumn(closeButton, 2);
        bar.Children.Add(closeButton);

        var bottomLine = new Border
        {
            Height = 1,
            Background = AppTheme.BorderBrush,
            VerticalAlignment = VerticalAlignment.Bottom,
            IsHitTestVisible = false,
        };
        Grid.SetColumnSpan(bottomLine, 3);
        bar.Children.Add(bottomLine);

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
        var xIcon = AppTheme.CreateIcon("M0 0 L10 10 M10 0 L0 10", 10, AppTheme.TextSecondaryBrush, 1.5);
        xIcon.HorizontalAlignment = HorizontalAlignment.Center;
        xIcon.VerticalAlignment = VerticalAlignment.Center;
        xIcon.Stretch = Stretch.None;

        var button = new Button
        {
            Width = 34,
            Height = 26,
            Content = xIcon,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = AppTheme.TextSecondaryBrush,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            Template = CaptionButtonTemplate,
            VerticalAlignment = VerticalAlignment.Center,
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
            button.Foreground = AppTheme.TextSecondaryBrush;
            xIcon.Stroke = AppTheme.TextSecondaryBrush;
        };
        return button;
    }

    private static readonly ControlTemplate CaptionButtonTemplate = BuildCaptionButtonTemplate();

    private static ControlTemplate BuildCaptionButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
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
        hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("CloseButtonHover")) { TargetName = "border" });
        template.Triggers.Add(hover);

        var pressed = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("DangerPressed")) { TargetName = "border" });
        template.Triggers.Add(pressed);

        return template;
    }
}
