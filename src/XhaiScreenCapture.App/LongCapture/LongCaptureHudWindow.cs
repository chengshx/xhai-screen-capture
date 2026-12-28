using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using XhaiScreenCapture.App.Interop;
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
/// 长截图浮动控制条（分层圆角小窗口，置顶，持有键盘焦点）：
/// 显示视口/当前拼接高度与状态提示，提供「自动滚动 / 保存 / 完成 / 取消」按钮与 Enter / Ctrl+S / Esc 快捷键。
/// 默认放在选区下方，空间不足移到上方，再不足移入选区内部；分层窗口不会被 SRCCOPY 区域截取捕获。
/// </summary>
internal sealed class LongCaptureHudWindow : Window
{
    public const double HudWidthDip = 700;
    public const double HudHeightDip = 108;

    private static readonly FontFamily UiFontFamily = new("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
    private static readonly Brush PanelBackground = FrozenBrush(0xF2, 0x17, 0x1A, 0x20);
    private static readonly Brush PanelBorder = FrozenBrush(0x44, 0xFF, 0xFF, 0xFF);
    private static readonly Brush TextBrush = FrozenBrush(0xFF, 0xF2, 0xF2, 0xF7);
    private static readonly Brush MutedBrush = FrozenBrush(0xFF, 0x9A, 0xA3, 0xB2);
    private static readonly Brush InfoBrush = FrozenBrush(0xFF, 0x7D, 0xD3, 0xFC);
    private static readonly Brush WarnBrush = FrozenBrush(0xFF, 0xFF, 0xD6, 0x0A);
    private static readonly Brush ErrorBrush = FrozenBrush(0xFF, 0xFF, 0x6B, 0x6B);
    private static readonly Brush AccentBrush = FrozenBrush(0xFF, 0x0A, 0x84, 0xFF);
    private static readonly Brush ButtonHoverBrush = FrozenBrush(0x33, 0xFF, 0xFF, 0xFF);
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

        Title = "xhai-longcapture-hud";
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
        FontFamily = UiFontFamily;
        Foreground = TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        InputMethod.SetIsInputMethodEnabled(this, false);

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // 标题行
        var headerRow = new Grid();
        headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        _headerText = new TextBlock
        {
            Text = $"长截图 · 视口 {selection.Width}×{selection.Height} · 当前高度 {selection.Height} px",
            FontSize = 13.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(_headerText, 0);
        headerRow.Children.Add(_headerText);
        var hint = new TextBlock
        {
            Text = "滚动页面自动拼接 · Enter 完成 · Ctrl+S 保存 · Esc 取消",
            FontSize = 11.5,
            Foreground = MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
        };
        Grid.SetColumn(hint, 1);
        headerRow.Children.Add(hint);
        Grid.SetRow(headerRow, 0);
        grid.Children.Add(headerRow);

        // 状态行
        _statusText = new TextBlock
        {
            Text = "正在准备…",
            FontSize = 12.5,
            Foreground = InfoBrush,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            Margin = new Thickness(0, 4, 0, 6),
        };
        AutomationProperties.SetName(_statusText, "长截图状态");
        Grid.SetRow(_statusText, 1);
        grid.Children.Add(_statusText);

        // 按钮行
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        _autoButton = CreateButton("自动滚动", "自动滚动", accent: false, width: 96);
        _autoButton.Click += (_, _) => _controller.ToggleAutoScroll();
        buttons.Children.Add(_autoButton);

        _saveButton = CreateButton("保存", "保存长截图", accent: false, width: 64);
        _saveButton.Click += (_, _) => _controller.RequestSave();
        buttons.Children.Add(_saveButton);

        _doneButton = CreateButton("完成", "完成长截图", accent: true, width: 84);
        _doneButton.FontWeight = FontWeights.SemiBold;
        _doneButton.Click += (_, _) => _controller.CompleteCopy();
        buttons.Children.Add(_doneButton);

        _cancelButton = CreateButton("取消", "取消长截图", accent: false, width: 64);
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
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 10, 14, 10),
            Child = grid,
            Focusable = true,
            FocusVisualStyle = null,
        };
        AutomationProperties.SetName(_root, "长截图控制条");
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
        _headerText.Text = $"长截图 · 视口 {viewportWidth}×{viewportHeight} · 当前高度 {totalHeight} px";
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
        _autoButton.Content = enabled ? "停止滚动" : "自动滚动";
        _autoButton.Background = enabled ? AccentBrush : ButtonHoverBrush;
        _autoButton.BorderBrush = enabled ? AccentBrush : Brushes.Transparent;
        _autoButton.Foreground = Brushes.White;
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

    private static Button CreateButton(string text, string automationName, bool accent, double width)
    {
        var button = new Button
        {
            Content = text,
            Width = width,
            Height = 30,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(8, 0, 8, 0),
            FontFamily = UiFontFamily,
            FontSize = 12.5,
            Focusable = false,
            Foreground = TextBrush,
            Background = accent ? AccentBrush : ButtonHoverBrush,
            BorderBrush = accent ? AccentBrush : Brushes.Transparent,
            BorderThickness = new Thickness(1),
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(button, automationName);
        return button;
    }

    private static ControlTemplate BuildButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(OpacityProperty, 0.82));
        template.Triggers.Add(hover);
        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(OpacityProperty, 0.62));
        template.Triggers.Add(pressed);
        return template;
    }

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
