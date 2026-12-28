using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using XhaiScreenCapture.Core.Annotations;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>
/// 选区工具栏：工具（矩形/椭圆/箭头/画笔/马赛克/文字）、5 色、3 档线宽、撤销/重做、保存、完成。
/// 只用代码构建，方便每个覆盖窗口各自持有一个实例。
/// </summary>
internal sealed class ToolbarControl : Border
{
    private static readonly FontFamily UiFontFamily = new("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
    private static readonly Brush TextBrush = FrozenBrush(0xFF, 0xF2, 0xF2, 0xF7);
    private static readonly Brush AccentBrush = FrozenBrush(0xFF, 0x0A, 0x84, 0xFF);
    private static readonly Brush WhiteBrush = FrozenBrush(0xFF, 0xFF, 0xFF, 0xFF);
    private static readonly Brush SelectedSwatchBackground = FrozenBrush(0x3D, 0xFF, 0xFF, 0xFF);

    private static readonly ControlTemplate ButtonTemplate = BuildButtonTemplate(6);
    private static readonly ControlTemplate SwatchButtonTemplate = BuildButtonTemplate(8);

    private readonly Dictionary<ToolKind, Button> _toolButtons = new();
    private readonly Dictionary<RgbColor, Button> _colorButtons = new();
    private readonly Dictionary<StrokeWidthTier, Button> _widthButtons = new();
    private readonly Button _undoButton;
    private readonly Button _redoButton;

    public ToolbarControl()
    {
        Background = new SolidColorBrush(Color.FromArgb(0xF2, 0x17, 0x19, 0x1F));
        BorderBrush = new SolidColorBrush(Color.FromArgb(0x3D, 0xFF, 0xFF, 0xFF));
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(10);
        Padding = new Thickness(8, 5, 8, 5);
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        Focusable = false;

        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false,
        };
        Child = panel;

        AddToolButtons(panel);
        panel.Children.Add(CreateSeparator());

        foreach (RgbColor color in RgbColor.Palette)
        {
            Button button = CreateColorButton(color);
            _colorButtons[color] = button;
            panel.Children.Add(button);
        }

        panel.Children.Add(CreateSeparator());

        foreach (StrokeWidthTier tier in new[] { StrokeWidthTier.Thin, StrokeWidthTier.Medium, StrokeWidthTier.Thick })
        {
            string label = tier switch
            {
                StrokeWidthTier.Thin => "细",
                StrokeWidthTier.Medium => "中",
                _ => "粗",
            };
            Button button = CreateTextButton(label, $"线宽 {label}");
            button.Click += (_, _) => WidthSelected?.Invoke(tier);
            _widthButtons[tier] = button;
            panel.Children.Add(button);
        }

        panel.Children.Add(CreateSeparator());

        _undoButton = CreateTextButton("撤销", "撤销 (Ctrl+Z)");
        _undoButton.Click += (_, _) => UndoClicked?.Invoke();
        panel.Children.Add(_undoButton);

        _redoButton = CreateTextButton("重做", "重做 (Ctrl+Y)");
        _redoButton.Click += (_, _) => RedoClicked?.Invoke();
        panel.Children.Add(_redoButton);

        panel.Children.Add(CreateSeparator());

        Button saveButton = CreateTextButton("保存", "保存 PNG (Ctrl+S)");
        saveButton.Click += (_, _) => SaveClicked?.Invoke();
        panel.Children.Add(saveButton);

        Button doneButton = CreateTextButton("完成", "完成并复制到剪贴板 (Enter)");
        doneButton.Background = AccentBrush;
        doneButton.BorderBrush = AccentBrush;
        doneButton.Foreground = WhiteBrush;
        doneButton.FontWeight = FontWeights.SemiBold;
        doneButton.Padding = new Thickness(10, 4, 10, 4);
        doneButton.Click += (_, _) => DoneClicked?.Invoke();
        panel.Children.Add(doneButton);

        panel.Children.Add(CreateSeparator());

        Button longCaptureButton = CreateTextButton("长截图", "长截图 (L)");
        longCaptureButton.Click += (_, _) => LongCaptureClicked?.Invoke();
        panel.Children.Add(longCaptureButton);

        Button pinButton = CreateTextButton("贴图", "贴图 (P)");
        pinButton.Click += (_, _) => PinClicked?.Invoke();
        panel.Children.Add(pinButton);

        Button ocrButton = CreateTextButton("提取文字", "提取文字 (O)");
        ocrButton.Click += (_, _) => OcrClicked?.Invoke();
        panel.Children.Add(ocrButton);

        UpdateState(ToolKind.Rectangle, RgbColor.Red, StrokeWidthTier.Medium, canUndo: false, canRedo: false);
    }

    public event Action<ToolKind>? ToolSelected;

    public event Action<RgbColor>? ColorSelected;

    public event Action<StrokeWidthTier>? WidthSelected;

    public event Action? UndoClicked;

    public event Action? RedoClicked;

    public event Action? SaveClicked;

    public event Action? DoneClicked;

    public event Action? LongCaptureClicked;

    public event Action? PinClicked;

    public event Action? OcrClicked;

    public void UpdateState(ToolKind activeTool, RgbColor activeColor, StrokeWidthTier activeWidth, bool canUndo, bool canRedo)
    {
        foreach ((ToolKind tool, Button button) in _toolButtons)
        {
            ApplyToggleStyle(button, tool == activeTool);
        }

        foreach ((RgbColor color, Button button) in _colorButtons)
        {
            bool active = color == activeColor;
            button.Background = active ? SelectedSwatchBackground : Brushes.Transparent;
            button.BorderBrush = active ? WhiteBrush : Brushes.Transparent;
            button.BorderThickness = new Thickness(active ? 1.5 : 1.0);
        }

        foreach ((StrokeWidthTier tier, Button button) in _widthButtons)
        {
            ApplyToggleStyle(button, tier == activeWidth);
        }

        _undoButton.IsEnabled = canUndo;
        _redoButton.IsEnabled = canRedo;
    }

    private void AddToolButtons(Panel panel)
    {
        (ToolKind Tool, string Label)[] tools =
        {
            (ToolKind.Rectangle, "矩形"),
            (ToolKind.Ellipse, "椭圆"),
            (ToolKind.Arrow, "箭头"),
            (ToolKind.Pen, "画笔"),
            (ToolKind.Mosaic, "马赛克"),
            (ToolKind.Text, "文字"),
        };

        foreach ((ToolKind tool, string label) in tools)
        {
            Button button = CreateTextButton(label, $"工具 {label}");
            button.Click += (_, _) => ToolSelected?.Invoke(tool);
            _toolButtons[tool] = button;
            panel.Children.Add(button);
        }
    }

    private Button CreateColorButton(RgbColor color)
    {
        string name = color == RgbColor.Red ? "红"
            : color == RgbColor.Yellow ? "黄"
            : color == RgbColor.Green ? "绿"
            : color == RgbColor.Blue ? "蓝"
            : "白";

        var swatch = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x80, 0x00, 0x00, 0x00)),
            BorderThickness = new Thickness(1),
            SnapsToDevicePixels = true,
        };

        var button = new Button
        {
            Content = swatch,
            Focusable = false,
            Width = 28,
            Height = 28,
            Padding = new Thickness(4),
            Margin = new Thickness(1, 0, 1, 0),
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(1),
            Template = SwatchButtonTemplate,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(button, $"颜色 {name}");
        button.Click += (_, _) => ColorSelected?.Invoke(color);
        return button;
    }

    private static Button CreateTextButton(string text, string automationName)
    {
        var button = new Button
        {
            Content = text,
            Focusable = false,
            FontFamily = UiFontFamily,
            FontSize = 12.5,
            Foreground = TextBrush,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(7, 4, 7, 4),
            Margin = new Thickness(1, 0, 1, 0),
            Template = ButtonTemplate,
            Cursor = Cursors.Hand,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };
        AutomationProperties.SetName(button, automationName);
        return button;
    }

    private static void ApplyToggleStyle(Button button, bool active)
    {
        button.Background = active ? AccentBrush : Brushes.Transparent;
        button.BorderBrush = active ? AccentBrush : Brushes.Transparent;
        button.Foreground = active ? WhiteBrush : TextBrush;
        button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
    }

    private static Border CreateSeparator() => new()
    {
        Width = 1,
        Height = 18,
        Background = new SolidColorBrush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)),
        Margin = new Thickness(5, 0, 5, 0),
        VerticalAlignment = VerticalAlignment.Center,
        SnapsToDevicePixels = true,
    };

    private static ControlTemplate BuildButtonTemplate(double cornerRadius)
    {
        var template = new ControlTemplate(typeof(Button));

        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new System.Windows.Data.Binding(nameof(ContentControl.Content)) { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);

        border.AppendChild(presenter);
        template.VisualTree = border;

        var hoverTrigger = new Trigger { Property = IsMouseOverProperty, Value = true };
        hoverTrigger.Setters.Add(new Setter(OpacityProperty, 0.82));
        template.Triggers.Add(hoverTrigger);

        var pressedTrigger = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressedTrigger.Setters.Add(new Setter(OpacityProperty, 0.62));
        template.Triggers.Add(pressedTrigger);

        var disabledTrigger = new Trigger { Property = IsEnabledProperty, Value = false };
        disabledTrigger.Setters.Add(new Setter(OpacityProperty, 0.32));
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    private static Brush FrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
