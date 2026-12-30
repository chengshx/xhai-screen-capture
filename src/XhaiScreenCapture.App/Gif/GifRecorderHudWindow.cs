using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Gif;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.App.Gif;

/// <summary>
/// v0.22 GIF 录制控制条（深色浮层，浅色/深色主题下保持一致）：
/// 显示计时/帧数/已录大小/上限；按钮「停止并保存」「取消」（中英文/UIA）；优先放在选区下方，不足移到上方/左右，最后兜底选区内侧。
/// </summary>
internal sealed class GifRecorderHudWindow : Window
{
    public const double HudWidthDip = 640;
    public const double HudHeightDip = 94;

    private static readonly Brush PanelBackground = AppTheme.FrozenBrush(0xF5, 0x20, 0x20, 0x20);
    private static readonly Brush PanelBorder = AppTheme.FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A);
    private static readonly Brush TextPrimary = AppTheme.FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush TextMuted = AppTheme.FrozenBrush(0xFF, 0xC5, 0xC5, 0xC5);
    private static readonly Brush AccentBrush = CreateAccentGradient();
    private static readonly Brush OnAccent = AppTheme.FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush ButtonBackground = AppTheme.FrozenBrush(0xFF, 0x2B, 0x2B, 0x2B);
    private static readonly Brush ButtonBorder = AppTheme.FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A);
    private static readonly ControlTemplate ButtonTemplate = BuildButtonTemplate();

    private readonly PixelRect _selection;
    private readonly MonitorInfo _monitor;
    private readonly Action _onStop;
    private readonly Action _onCancel;
    private TextBlock _timerText = null!;
    private TextBlock _statusText = null!;
    private IntPtr _hwnd;

    public PixelRect BoundsPhysical { get; private set; }

    public GifRecorderHudWindow(PixelRect selection, MonitorInfo monitor, Action onStop, Action onCancel)
    {
        _selection = selection;
        _monitor = monitor;
        _onStop = onStop;
        _onCancel = onCancel;

        Title = AppBrand.WindowTitle(Loc.T("GIF 录制"));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        Width = HudWidthDip;
        Height = HudHeightDip;
        FontFamily = AppTheme.FontFamily;
        Foreground = TextPrimary;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        InputMethod.SetIsInputMethodEnabled(this, false);

        var panel = new Border
        {
            Background = PanelBackground,
            BorderBrush = PanelBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14, 10, 14, 10),
            SnapsToDevicePixels = true,
            Child = BuildContent(),
        };
        AutomationProperties.SetName(panel, Loc.T("GIF 录制控制条"));
        Content = panel;
        SourceInitialized += OnSourceInitialized;
    }

    private UIElement BuildContent()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var accent = new Border
        {
            Width = 4,
            Height = 16,
            CornerRadius = new CornerRadius(2),
            Background = AccentBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
        };
        Grid.SetColumn(accent, 0);
        header.Children.Add(accent);
        var title = new TextBlock
        {
            Text = Loc.T("GIF 录屏"),
            FontSize = 13.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextPrimary,
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(title, 1);
        header.Children.Add(title);
        _timerText = new TextBlock
        {
            Text = "00:00.0",
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            Foreground = TextPrimary,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(16, 0, 8, 0),
        };
        Grid.SetColumn(_timerText, 2);
        header.Children.Add(_timerText);
        var hint = new TextBlock
        {
            Text = Loc.T("录制中 · 再次按热键停止"),
            FontSize = 11.5,
            Foreground = TextMuted,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
        };
        Grid.SetColumn(hint, 3);
        header.Children.Add(hint);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var footer = new Grid { Margin = new Thickness(0, 9, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _statusText = new TextBlock
        {
            Text = string.Empty,
            FontSize = 12,
            Foreground = TextMuted,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        AutomationProperties.SetAutomationId(_statusText, "GifRecordingStatus");
        Grid.SetColumn(_statusText, 0);
        footer.Children.Add(_statusText);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        Button stop = CreateButton(Loc.T("停止并保存"), Loc.T("GIF 录制停止并保存"), primary: true, width: Loc.IsEnglish ? 122 : 112);
        stop.Click += (_, _) => _onStop();
        buttons.Children.Add(stop);
        Button cancel = CreateButton(Loc.T("取消"), Loc.T("GIF 录制取消"), primary: false, width: 72);
        cancel.Margin = new Thickness(8, 0, 0, 0);
        cancel.Click += (_, _) => _onCancel();
        buttons.Children.Add(cancel);
        Grid.SetColumn(buttons, 1);
        footer.Children.Add(buttons);
        Grid.SetRow(footer, 1);
        root.Children.Add(footer);
        return root;
    }

    public void UpdateState(double elapsedMs, int frameCount, long bytes, int maxSeconds)
    {
        _timerText.Text = GifRecordingRules.FormatElapsed(elapsedMs);
        _statusText.Text = Loc.F($"{frameCount} 帧 · {GifRecordingRules.FormatBytes(bytes)} · 上限 {maxSeconds} 秒");
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE));
        try
        {
            NativeMethods.SetWindowDisplayAffinity(_hwnd, NativeMethods.WDA_EXCLUDEFROMCAPTURE);
        }
        catch
        {
            // 旧系统忽略；定位优先放在选区外。
        }

        (double LeftDip, double TopDip) = ComputePlacement();
        int width = Math.Max(1, (int)Math.Round(HudWidthDip * _monitor.ScaleX));
        int height = Math.Max(1, (int)Math.Round(HudHeightDip * _monitor.ScaleY));
        int x = _monitor.Bounds.X + (int)Math.Round(LeftDip * _monitor.ScaleX);
        int y = _monitor.Bounds.Y + (int)Math.Round(TopDip * _monitor.ScaleY);
        BoundsPhysical = new PixelRect(x, y, width, height);
        NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, x, y, width, height, NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    private (double Left, double Top) ComputePlacement()
    {
        double sx = _monitor.ScaleX > 0.1 ? _monitor.ScaleX : 1;
        double sy = _monitor.ScaleY > 0.1 ? _monitor.ScaleY : 1;
        double selLeft = (_selection.X - _monitor.Bounds.X) / sx;
        double selTop = (_selection.Y - _monitor.Bounds.Y) / sy;
        double selRight = (_selection.Right - _monitor.Bounds.X) / sx;
        double selBottom = (_selection.Bottom - _monitor.Bounds.Y) / sy;
        double monitorW = _monitor.Bounds.Width / sx;
        double monitorH = _monitor.Bounds.Height / sy;
        const double gap = 10;
        const double margin = 8;
        double maxLeft = Math.Max(0, monitorW - HudWidthDip - margin);
        double maxTop = Math.Max(0, monitorH - HudHeightDip - margin);
        double centerLeft = Math.Clamp((selLeft + selRight - HudWidthDip) / 2, margin, maxLeft);
        if (selBottom + gap + HudHeightDip <= monitorH - margin)
        {
            return (centerLeft, selBottom + gap);
        }

        if (selTop - gap - HudHeightDip >= margin)
        {
            return (centerLeft, selTop - gap - HudHeightDip);
        }

        if (selRight + gap + HudWidthDip <= monitorW - margin)
        {
            return (selRight + gap, Math.Clamp(selTop, margin, maxTop));
        }

        if (selLeft - gap - HudWidthDip >= margin)
        {
            return (selLeft - gap - HudWidthDip, Math.Clamp(selTop, margin, maxTop));
        }

        // 全屏/接近全屏选区：兜底放在选区内底部（WDA_EXCLUDEFROMCAPTURE 避免进入录制帧）。
        return (Math.Clamp(selRight - HudWidthDip - 10, margin, maxLeft), Math.Clamp(selBottom - HudHeightDip - 10, margin, maxTop));
    }

    private static Button CreateButton(string text, string automationName, bool primary, double width)
    {
        var button = new Button
        {
            Content = text,
            Width = width,
            Height = 30,
            Padding = new Thickness(8, 0, 8, 0),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = primary ? OnAccent : TextPrimary,
            Background = primary ? AccentBrush : ButtonBackground,
            BorderBrush = primary ? Brushes.Transparent : ButtonBorder,
            BorderThickness = new Thickness(1),
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            Focusable = false,
            VerticalAlignment = VerticalAlignment.Center,
            FocusVisualStyle = null,
        };
        AutomationProperties.SetName(button, automationName);
        return button;
    }

    private static ControlTemplate BuildButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty, new System.Windows.Data.Binding(nameof(ContentControl.Content)) { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(UIElement.OpacityProperty, 0.88) { TargetName = "border" });
        template.Triggers.Add(hover);
        var pressed = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.70) { TargetName = "border" });
        template.Triggers.Add(pressed);
        return template;
    }

    private static Brush CreateAccentGradient()
    {
        var brush = new LinearGradientBrush(Color.FromRgb(0x25, 0x63, 0xEB), Color.FromRgb(0x0E, 0xA5, 0xE9), new Point(0, 0), new Point(1, 1));
        brush.Freeze();
        return brush;
    }
}
