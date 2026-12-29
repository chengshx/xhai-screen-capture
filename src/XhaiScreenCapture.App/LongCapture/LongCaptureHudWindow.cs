using System.ComponentModel;
using XhaiScreenCapture.Core.Ui;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;

namespace XhaiScreenCapture.App.LongCapture;

internal enum HudTone
{
    Normal,
    Info,
    Warn,
    Error,
}

/// <summary>
/// 长截图浮动控制条（v0.4 主题化分层圆角小窗口，置顶，持有键盘焦点）：
/// 显示视口/当前拼接高度与状态提示，提供「自动滚动 / 保存 / 完成 / 取消」按钮与 Enter / Ctrl+S / Esc 快捷键。
/// 默认放在选区下方，空间不足移到上方，再不足移入选区内部；分层窗口不会被 SRCCOPY 区域截取捕获。
/// </summary>
internal sealed class LongCaptureHudWindow : Window
{
    public static double HudWidthDip => Loc.IsEnglish ? 980 : 700;
    public const double HudHeightDip = 108;

    // v0.8 深色浮层与风格 A 协调：面板 #202020、按钮 #2B2B2B、细描边 #3A3A3A、蓝青渐变强调 #2563EB→#0EA5E9（白字）。
    private static readonly Brush PanelBackground = AppTheme.FrozenBrush(0xF5, 0x20, 0x20, 0x20);
    private static readonly Brush PanelBorder = AppTheme.FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A);
    private static readonly Brush TextBrush = AppTheme.OnDarkTextBrush;
    private static readonly Brush MutedBrush = AppTheme.OnDarkMutedBrush;
    private static readonly Brush InfoBrush = AppTheme.FrozenBrush(0xFF, 0x38, 0xBD, 0xF8);
    private static readonly Brush WarnBrush = AppTheme.FrozenBrush(0xFF, 0xFC, 0xE1, 0x00);
    private static readonly Brush ErrorBrush = AppTheme.FrozenBrush(0xFF, 0xFF, 0x99, 0xA4);
    private static readonly Brush AccentBrush = CreateAccentGradient();
    private static readonly Brush OnAccentBrush = AppTheme.FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush ButtonBackground = AppTheme.FrozenBrush(0xFF, 0x2B, 0x2B, 0x2B);
    private static readonly Brush ButtonHover = AppTheme.FrozenBrush(0x1A, 0xFF, 0xFF, 0xFF);
    private static readonly Brush ButtonPressed = AppTheme.FrozenBrush(0x2E, 0xFF, 0xFF, 0xFF);
    private static readonly Brush ButtonBorder = AppTheme.FrozenBrush(0xFF, 0x3A, 0x3A, 0x3A);
    private static readonly ControlTemplate ButtonTemplate = BuildButtonTemplate();

    private readonly LongCaptureController _controller;
    private readonly PixelRect _selection;
    private readonly MonitorInfo _monitor;
    private readonly TextBlock _headerText;
    private readonly TextBlock _statusText;
    private readonly Button _autoButton;
    private readonly Button _saveButton;
    private readonly Button _doneButton;
    private readonly Button _cancelButton;
    private readonly Border _root;

    private IntPtr _hwnd;
    private bool _allowClose;
    private bool _closed;

    public LongCaptureHudWindow(LongCaptureController controller, PixelRect selection, MonitorInfo monitor)
    {
        _controller = controller;
        _selection = selection;
        _monitor = monitor;

        Title = AppBrand.WindowTitle(Loc.T("长截图"));
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        ShowActivated = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = 0;
        Top = 0;
        Width = HudWidthDip;
        Height = HudHeightDip;
        FontFamily = AppTheme.FontFamily;
        Foreground = TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        InputMethod.SetIsInputMethodEnabled(this, false);

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // 标题行：左侧强调条 + 标题 + 右侧快捷键提示
        var headerRow = new Grid();
        headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var accentBar = new Border
        {
            Width = 4,
            Height = 16,
            CornerRadius = new CornerRadius(2),
            Background = AccentBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
        };
        Grid.SetColumn(accentBar, 0);
        headerRow.Children.Add(accentBar);

        _headerText = new TextBlock
        {
            Text = Loc.F($"长截图 · 视口 {selection.Width}×{selection.Height} · 当前高度 {selection.Height} px"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(_headerText, 1);
        headerRow.Children.Add(_headerText);

        var hint = new TextBlock
        {
            Text = Loc.T("滚动页面自动拼接 · Enter 完成 · Ctrl+S 保存 · Esc 取消"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(hint, 2);
        headerRow.Children.Add(hint);
        Grid.SetRow(headerRow, 0);
        grid.Children.Add(headerRow);

        // 状态行
        _statusText = new TextBlock
        {
            Text = Loc.T("正在准备…"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = InfoBrush,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            Margin = new Thickness(12, 5, 0, 6),
        };
        AutomationProperties.SetName(_statusText, Loc.T("长截图状态"));
        Grid.SetRow(_statusText, 1);
        grid.Children.Add(_statusText);

        // 按钮行
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        _autoButton = CreateButton(Loc.T("自动滚动"), Loc.T("自动滚动"), primary: false, width: 98);
        _autoButton.Click += (_, _) => _controller.ToggleAutoScroll();
        buttons.Children.Add(_autoButton);

        _saveButton = CreateButton(Loc.T("保存"), Loc.T("保存长截图"), primary: false, width: 64);
        _saveButton.Click += (_, _) => _controller.RequestSave();
        buttons.Children.Add(_saveButton);

        _doneButton = CreateButton(Loc.T("完成"), Loc.T("完成长截图"), primary: true, width: 84);
        _doneButton.Click += (_, _) => _controller.CompleteCopy();
        buttons.Children.Add(_doneButton);

        _cancelButton = CreateButton(Loc.T("取消"), Loc.T("取消长截图"), primary: false, width: 64);
        _cancelButton.Margin = new Thickness(0);
        _cancelButton.Click += (_, _) => _controller.CancelLongCapture();
        buttons.Children.Add(_cancelButton);
        Grid.SetRow(buttons, 2);
        grid.Children.Add(buttons);

        _root = new Border
        {
            Background = PanelBackground,
            BorderBrush = PanelBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 11, 14, 11),
            Child = grid,
            Focusable = true,
            FocusVisualStyle = null,
            SnapsToDevicePixels = true,
        };
        AutomationProperties.SetName(_root, Loc.T("长截图控制条"));
        Content = _root;

        SourceInitialized += OnSourceInitialized;
        Loaded += (_, _) => FocusRoot();
        Activated += (_, _) => FocusRoot();
        Closing += OnClosing;
        Closed += (_, _) => _closed = true;
        PreviewKeyDown += (_, e) => _controller.HandleHudKey(e);
    }

    public PixelRect BoundsPhysical { get; private set; }

    public bool IsClosed => _closed;

    public void SetHeader(int viewportWidth, int viewportHeight, int totalHeight)
    {
        _headerText.Text = Loc.F($"长截图 · 视口 {viewportWidth}×{viewportHeight} · 当前高度 {totalHeight} px");
    }

    public void SetStatus(string text, HudTone tone)
    {
        _statusText.Text = text;
        _statusText.Foreground = tone switch
        {
            HudTone.Info => InfoBrush,
            HudTone.Warn => WarnBrush,
            HudTone.Error => ErrorBrush,
            _ => TextBrush,
        };
    }

    public void SetAuto(bool enabled)
    {
        _autoButton.Content = enabled ? Loc.T("停止滚动") : Loc.T("自动滚动");
        _autoButton.Background = enabled ? AccentBrush : ButtonBackground;
        _autoButton.BorderBrush = enabled ? Brushes.Transparent : ButtonBorder;
        _autoButton.Foreground = enabled ? OnAccentBrush : TextBrush;
    }

    public void FocusRoot()
    {
        if (_closed)
        {
            return;
        }

        try
        {
            _root.Focus();
            Keyboard.Focus(_root);
        }
        catch
        {
            // 忽略焦点失败（窗口尚未激活）。
        }
    }

    public void ActivateAndFocus()
    {
        if (_closed)
        {
            return;
        }

        Activate();
        FocusRoot();
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(FocusRoot));
    }

    /// <summary>当 HUD 落入选区内部时，截帧前临时隐藏，避免（分层）HUD 被屏幕 BitBlt 合成进拼接帧。</summary>
    public void HideTemporarilyForCapture()
    {
        if (_hwnd != IntPtr.Zero && !_closed)
        {
            NativeMethods.ShowWindow(_hwnd, 0); // SW_HIDE
            NativeMethods.DwmFlush();
        }
    }

    public void ShowAfterCapture()
    {
        if (_hwnd != IntPtr.Zero && !_closed)
        {
            NativeMethods.ShowWindow(_hwnd, 4); // SW_SHOWNOACTIVATE
            NativeMethods.DwmFlush();
        }
    }

    public void CloseFromController()
    {
        _allowClose = true;
        if (!_closed)
        {
            Close();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose || _closed)
        {
            return;
        }

        // Alt+F4 等用户关闭：不直接销毁，转为取消长截图并恢复覆盖层。
        e.Cancel = true;
        _controller.CancelLongCapture();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        long exStyle = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle | NativeMethods.WS_EX_TOOLWINDOW));

        ToolbarPlacementResult placement = ToolbarPlacement.Compute(_selection, _monitor, HudWidthDip, HudHeightDip);
        int width = Math.Max(1, (int)Math.Round(HudWidthDip * _monitor.ScaleX));
        int height = Math.Max(1, (int)Math.Round(HudHeightDip * _monitor.ScaleY));
        int x = _monitor.Bounds.X + (int)Math.Round(placement.Left * _monitor.ScaleX);
        int y = _monitor.Bounds.Y + (int)Math.Round(placement.Top * _monitor.ScaleY);
        BoundsPhysical = new PixelRect(x, y, width, height);
        NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, x, y, width, height, NativeMethods.SWP_SHOWWINDOW);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        e.Handled = _controller.HandleHudWheel(e.Delta);
    }

    private static Button CreateButton(string text, string automationName, bool primary, double width)
    {
        var button = new Button
        {
            Content = text,
            Width = width,
            Height = 30,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(8, 0, 8, 0),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
            Focusable = false,
            Foreground = primary ? OnAccentBrush : TextBrush,
            Background = primary ? AccentBrush : ButtonBackground,
            BorderBrush = primary ? Brushes.Transparent : ButtonBorder,
            BorderThickness = new Thickness(1),
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            FocusVisualStyle = null,
        };
        AutomationProperties.SetName(button, automationName);
        return button;
    }

    private static Brush CreateAccentGradient()
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(0x25, 0x63, 0xEB),
            Color.FromRgb(0x0E, 0xA5, 0xE9),
            new Point(0, 0),
            new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static ControlTemplate BuildButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var root = new FrameworkElementFactory(typeof(Grid));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        root.AppendChild(border);
        var overlay = new FrameworkElementFactory(typeof(Border)) { Name = "overlay" };
        overlay.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        overlay.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        overlay.SetValue(UIElement.IsHitTestVisibleProperty, false);
        root.AppendChild(overlay);
        template.VisualTree = root;

        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, ButtonHover) { TargetName = "overlay" });
        template.Triggers.Add(hover);
        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, ButtonPressed) { TargetName = "overlay" });
        template.Triggers.Add(pressed);
        var disabled = new Trigger { Property = IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.4) { TargetName = "border" });
        template.Triggers.Add(disabled);
        return template;
    }
}
