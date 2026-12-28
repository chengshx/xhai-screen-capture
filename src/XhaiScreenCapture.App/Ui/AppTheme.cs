using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using XhaiScreenCapture.Core.Ui;
using ShapePath = System.Windows.Shapes.Path;

namespace XhaiScreenCapture.App.Ui;

internal enum AppButtonKind
{
    Primary,
    Secondary,
    Ghost,
    Danger,
}

/// <summary>
/// v0.4 统一视觉主题：色板、圆角、间距、按钮主次、圆角输入框、现代复选框、Tooltip 与界面字体。
/// 所有 WPF 窗口/控件共享本类资源；界面字体通过 <see cref="ApplyFontSource"/> 全局切换并广播 FontChanged。
/// </summary>
internal static class AppTheme
{
    // ---- 色板（Slate / Blue 体系，简洁克制） ----
    public static readonly Color WindowBackgroundColor = Color.FromRgb(0xF3, 0xF5, 0xF9);
    public static readonly Color SurfaceColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
    public static readonly Color SurfaceMutedColor = Color.FromRgb(0xF8, 0xFA, 0xFC);
    public static readonly Color BorderColor = Color.FromRgb(0xE2, 0xE8, 0xF0);
    public static readonly Color BorderStrongColor = Color.FromRgb(0xCB, 0xD5, 0xE1);
    public static readonly Color TextColor = Color.FromRgb(0x0F, 0x17, 0x2A);
    public static readonly Color TextSecondaryColor = Color.FromRgb(0x47, 0x55, 0x69);
    public static readonly Color TextMutedColor = Color.FromRgb(0x64, 0x74, 0x8B);
    public static readonly Color AccentColor = Color.FromRgb(0x25, 0x63, 0xEB);
    public static readonly Color AccentHoverColor = Color.FromRgb(0x1D, 0x4E, 0xD8);
    public static readonly Color AccentPressedColor = Color.FromRgb(0x1E, 0x40, 0xAF);
    public static readonly Color AccentSoftColor = Color.FromRgb(0xDB, 0xEA, 0xFE);
    public static readonly Color FocusRingColor = Color.FromRgb(0x93, 0xC5, 0xFD);
    public static readonly Color DangerColor = Color.FromRgb(0xDC, 0x26, 0x26);
    public static readonly Color DangerHoverColor = Color.FromRgb(0xB9, 0x1C, 0x1C);
    public static readonly Color DangerPressedColor = Color.FromRgb(0x99, 0x1B, 0x1B);
    public static readonly Color DangerSoftColor = Color.FromRgb(0xFE, 0xF2, 0xF2);
    public static readonly Color DangerBorderColor = Color.FromRgb(0xFE, 0xCA, 0xCA);
    public static readonly Color SuccessColor = Color.FromRgb(0x15, 0x80, 0x3D);
    public static readonly Color SuccessSoftColor = Color.FromRgb(0xEC, 0xFD, 0xF5);
    public static readonly Color SuccessBorderColor = Color.FromRgb(0xBB, 0xF7, 0xD0);
    public static readonly Color WarningColor = Color.FromRgb(0xB4, 0x53, 0x09);
    public static readonly Color WarningSoftColor = Color.FromRgb(0xFF, 0xFB, 0xEB);
    public static readonly Color WarningBorderColor = Color.FromRgb(0xFD, 0xE6, 0x8A);
    public static readonly Color DarkPanelColor = Color.FromRgb(0x11, 0x18, 0x27);
    public static readonly Color DarkBorderColor = Color.FromRgb(0x33, 0x41, 0x55);

    public static readonly SolidColorBrush WindowBackgroundBrush = FrozenBrush(0xFF, WindowBackgroundColor);
    public static readonly SolidColorBrush SurfaceBrush = FrozenBrush(0xFF, SurfaceColor);
    public static readonly SolidColorBrush SurfaceMutedBrush = FrozenBrush(0xFF, SurfaceMutedColor);
    public static readonly SolidColorBrush BorderBrush = FrozenBrush(0xFF, BorderColor);
    public static readonly SolidColorBrush BorderStrongBrush = FrozenBrush(0xFF, BorderStrongColor);
    public static readonly SolidColorBrush TextBrush = FrozenBrush(0xFF, TextColor);
    public static readonly SolidColorBrush TextSecondaryBrush = FrozenBrush(0xFF, TextSecondaryColor);
    public static readonly SolidColorBrush MutedBrush = FrozenBrush(0xFF, TextMutedColor);
    public static readonly SolidColorBrush AccentBrush = FrozenBrush(0xFF, AccentColor);
    public static readonly SolidColorBrush AccentHoverBrush = FrozenBrush(0xFF, AccentHoverColor);
    public static readonly SolidColorBrush AccentPressedBrush = FrozenBrush(0xFF, AccentPressedColor);
    public static readonly SolidColorBrush AccentSoftBrush = FrozenBrush(0xFF, AccentSoftColor);
    public static readonly SolidColorBrush FocusRingBrush = FrozenBrush(0xFF, FocusRingColor);
    public static readonly SolidColorBrush DangerBrush = FrozenBrush(0xFF, DangerColor);
    public static readonly SolidColorBrush DangerHoverBrush = FrozenBrush(0xFF, DangerHoverColor);
    public static readonly SolidColorBrush DangerPressedBrush = FrozenBrush(0xFF, DangerPressedColor);
    public static readonly SolidColorBrush DangerSoftBrush = FrozenBrush(0xFF, DangerSoftColor);
    public static readonly SolidColorBrush DangerBorderBrush = FrozenBrush(0xFF, DangerBorderColor);
    public static readonly SolidColorBrush SuccessBrush = FrozenBrush(0xFF, SuccessColor);
    public static readonly SolidColorBrush SuccessSoftBrush = FrozenBrush(0xFF, SuccessSoftColor);
    public static readonly SolidColorBrush SuccessBorderBrush = FrozenBrush(0xFF, SuccessBorderColor);
    public static readonly SolidColorBrush WarningBrush = FrozenBrush(0xFF, WarningColor);
    public static readonly SolidColorBrush WarningSoftBrush = FrozenBrush(0xFF, WarningSoftColor);
    public static readonly SolidColorBrush WarningBorderBrush = FrozenBrush(0xFF, WarningBorderColor);
    public static readonly SolidColorBrush DarkPanelBrush = FrozenBrush(0xFF, DarkPanelColor);
    public static readonly SolidColorBrush DarkBorderBrush = FrozenBrush(0xFF, DarkBorderColor);
    public static readonly SolidColorBrush OnDarkTextBrush = FrozenBrush(0xFF, 0xF1, 0xF5, 0xF9);
    public static readonly SolidColorBrush OnDarkMutedBrush = FrozenBrush(0xFF, 0x94, 0xA3, 0xB8);
    public static readonly SolidColorBrush HoverOverlayBrush = FrozenBrush(0x1F, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush PressedOverlayBrush = FrozenBrush(0x38, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush SelectedDarkBrush = FrozenBrush(0xFF, 0x25, 0x63, 0xEB);
    public static readonly SolidColorBrush NeutralHoverBrush = FrozenBrush(0xFF, 0xF1, 0xF5, 0xF9);
    public static readonly SolidColorBrush NeutralPressedBrush = FrozenBrush(0xFF, 0xE2, 0xE8, 0xF0);

    private static readonly Dictionary<AppButtonKind, ControlTemplate> ButtonTemplates = new();
    private static readonly ControlTemplate CheckBoxTemplate = BuildCheckBoxTemplate();
    private static readonly ControlTemplate TextBoxTemplate = BuildTextBoxTemplate();
    private static readonly ControlTemplate ToolTipTemplate = BuildToolTipTemplate();

    private static FontFamily _fontFamily = CreateFontFamily(UiFontResolver.DefaultFallbackSource);
    private static string _fontSource = UiFontResolver.DefaultFallbackSource;

    public static FontFamily FontFamily => _fontFamily;

    public static string FontSource => _fontSource;

    public static event Action? FontChanged;

    public static void ApplyFontSource(string? source)
    {
        string clean = string.IsNullOrWhiteSpace(source) ? UiFontResolver.DefaultFallbackSource : source.Trim();
        _fontSource = clean;
        _fontFamily = CreateFontFamily(clean);
        FontChanged?.Invoke();
    }

    public static FontFamily FontFamilyForSource(string? source) =>
        CreateFontFamily(string.IsNullOrWhiteSpace(source) ? UiFontResolver.DefaultFallbackSource : source.Trim());

    private static FontFamily CreateFontFamily(string source)
    {
        try
        {
            return new FontFamily($"{source}, Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
        }
        catch
        {
            return new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");
        }
    }

    public static Typeface CreateTypeface(FontWeight weight) =>
        new(FontFamily, FontStyles.Normal, weight, FontStretches.Normal);

    public static SolidColorBrush FrozenBrush(byte a, byte r, byte g, byte b) => FrozenBrush(a, Color.FromRgb(r, g, b));

    public static SolidColorBrush FrozenBrush(byte a, Color color)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    // ------------------------------------------------------------------ 按钮

    public static Button CreateButton(string text, AppButtonKind kind = AppButtonKind.Secondary, double? width = null, double height = 34)
    {
        var button = new Button
        {
            Content = text,
            Height = height,
            Padding = new Thickness(14, 0, 14, 0),
            FontFamily = FontFamily,
            FontSize = 13,
            FontWeight = kind == AppButtonKind.Primary ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = kind is AppButtonKind.Primary or AppButtonKind.Danger ? Brushes.White : TextBrush,
            Background = kind switch
            {
                AppButtonKind.Primary => AccentBrush,
                AppButtonKind.Danger => DangerBrush,
                AppButtonKind.Ghost => Brushes.Transparent,
                _ => SurfaceBrush,
            },
            BorderBrush = kind switch
            {
                AppButtonKind.Primary => AccentBrush,
                AppButtonKind.Danger => DangerBrush,
                AppButtonKind.Ghost => Brushes.Transparent,
                _ => BorderStrongBrush,
            },
            BorderThickness = new Thickness(1),
            Template = GetButtonTemplate(kind),
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (width.HasValue)
        {
            button.Width = width.Value;
            button.Padding = new Thickness(8, 0, 8, 0);
        }

        return button;
    }

    private static ControlTemplate GetButtonTemplate(AppButtonKind kind)
    {
        if (ButtonTemplates.TryGetValue(kind, out ControlTemplate? existing))
        {
            return existing;
        }

        ControlTemplate created = BuildButtonTemplate(kind);
        ButtonTemplates[kind] = created;
        return created;
    }

    private static ControlTemplate BuildButtonTemplate(AppButtonKind kind)
    {
        Brush hoverBackground;
        Brush pressedBackground;
        Brush hoverBorder;
        switch (kind)
        {
            case AppButtonKind.Primary:
                hoverBackground = AccentHoverBrush;
                pressedBackground = AccentPressedBrush;
                hoverBorder = AccentHoverBrush;
                break;
            case AppButtonKind.Danger:
                hoverBackground = DangerHoverBrush;
                pressedBackground = DangerPressedBrush;
                hoverBorder = DangerHoverBrush;
                break;
            case AppButtonKind.Ghost:
                hoverBackground = NeutralHoverBrush;
                pressedBackground = NeutralPressedBrush;
                hoverBorder = BorderBrush;
                break;
            default:
                hoverBackground = NeutralHoverBrush;
                pressedBackground = NeutralPressedBrush;
                hoverBorder = BorderStrongBrush;
                break;
        }

        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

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
        hover.Setters.Add(new Setter(Border.BackgroundProperty, hoverBackground) { TargetName = "border" });
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, hoverBorder) { TargetName = "border" });
        template.Triggers.Add(hover);

        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, pressedBackground) { TargetName = "border" });
        template.Triggers.Add(pressed);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, FocusRingBrush) { TargetName = "border" });
        template.Triggers.Add(focused);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45) { TargetName = "border" });
        template.Triggers.Add(disabled);

        return template;
    }

    // ------------------------------------------------------------------ 复选框

    public static void StyleCheckBox(CheckBox box, double fontSize = 13)
    {
        box.FontFamily = FontFamily;
        box.FontSize = fontSize;
        box.Foreground = TextBrush;
        box.Template = CheckBoxTemplate;
        box.Cursor = Cursors.Hand;
        box.FocusVisualStyle = null;
        box.VerticalContentAlignment = VerticalAlignment.Center;
        box.SnapsToDevicePixels = true;
    }

    private static ControlTemplate BuildCheckBoxTemplate()
    {
        var template = new ControlTemplate(typeof(CheckBox));
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panel.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var box = new FrameworkElementFactory(typeof(Border)) { Name = "box" };
        box.SetValue(FrameworkElement.WidthProperty, 18.0);
        box.SetValue(FrameworkElement.HeightProperty, 18.0);
        box.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        box.SetValue(Border.BackgroundProperty, SurfaceBrush);
        box.SetValue(Border.BorderBrushProperty, BorderStrongBrush);
        box.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
        box.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        box.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var check = new FrameworkElementFactory(typeof(ShapePath)) { Name = "check" };
        check.SetValue(ShapePath.DataProperty, Geometry.Parse("M1.5 4.6 L4.2 7.3 L9 1.8"));
        check.SetValue(ShapePath.StrokeProperty, Brushes.White);
        check.SetValue(ShapePath.StrokeThicknessProperty, 1.9);
        check.SetValue(ShapePath.StrokeStartLineCapProperty, PenLineCap.Round);
        check.SetValue(ShapePath.StrokeEndLineCapProperty, PenLineCap.Round);
        check.SetValue(ShapePath.StrokeLineJoinProperty, PenLineJoin.Round);
        check.SetValue(FrameworkElement.WidthProperty, 11.0);
        check.SetValue(FrameworkElement.HeightProperty, 9.0);
        check.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        check.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        check.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        box.AppendChild(check);

        var content = new FrameworkElementFactory(typeof(ContentPresenter)) { Name = "content" };
        content.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        content.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        content.SetValue(FrameworkElement.MarginProperty, new Thickness(9, 0, 0, 0));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        content.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        content.SetValue(TextElement.FontFamilyProperty, new TemplateBindingExtension(Control.FontFamilyProperty));
        content.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));

        panel.AppendChild(box);
        panel.AppendChild(content);
        template.VisualTree = panel;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, AccentBrush) { TargetName = "box" });
        template.Triggers.Add(hover);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, AccentBrush) { TargetName = "box" });
        template.Triggers.Add(focused);

        var isChecked = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        isChecked.Setters.Add(new Setter(Border.BackgroundProperty, AccentBrush) { TargetName = "box" });
        isChecked.Setters.Add(new Setter(Border.BorderBrushProperty, AccentBrush) { TargetName = "box" });
        isChecked.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible) { TargetName = "check" });
        template.Triggers.Add(isChecked);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5));
        template.Triggers.Add(disabled);

        return template;
    }

    // ------------------------------------------------------------------ 文本框

    public static void StyleTextBox(TextBox box, bool multiline = false)
    {
        box.FontFamily = FontFamily;
        box.FontSize = 13;
        box.Foreground = TextBrush;
        box.Background = SurfaceBrush;
        box.BorderBrush = BorderStrongBrush;
        box.BorderThickness = new Thickness(1);
        box.Padding = multiline ? new Thickness(12, 10, 12, 10) : new Thickness(10, 0, 10, 0);
        box.CaretBrush = TextBrush;
        box.SelectionBrush = AccentSoftBrush;
        box.Template = TextBoxTemplate;
        box.FocusVisualStyle = null;
        box.SnapsToDevicePixels = true;
        if (!multiline)
        {
            box.VerticalContentAlignment = VerticalAlignment.Center;
        }
    }

    private static ControlTemplate BuildTextBoxTemplate()
    {
        var template = new ControlTemplate(typeof(TextBox));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var scroll = new FrameworkElementFactory(typeof(ScrollViewer)) { Name = "PART_ContentHost" };
        scroll.SetValue(ScrollViewer.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        scroll.SetValue(FrameworkElement.FocusableProperty, false);
        border.AppendChild(scroll);
        template.VisualTree = border;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, BorderStrongBrush) { TargetName = "border" });
        template.Triggers.Add(hover);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, AccentBrush) { TargetName = "border" });
        template.Triggers.Add(focused);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.55) { TargetName = "border" });
        disabled.Setters.Add(new Setter(Border.BackgroundProperty, SurfaceMutedBrush) { TargetName = "border" });
        template.Triggers.Add(disabled);

        return template;
    }

    // ------------------------------------------------------------------ ToolTip

    public static ToolTip CreateToolTip(string text) => new()
    {
        Content = text,
        FontFamily = FontFamily,
        FontSize = 12,
        Foreground = OnDarkTextBrush,
        Background = DarkPanelBrush,
        BorderBrush = DarkBorderBrush,
        BorderThickness = new Thickness(1),
        Padding = new Thickness(9, 5, 9, 5),
        Template = ToolTipTemplate,
        HasDropShadow = true,
    };

    public static void SetToolTip(FrameworkElement element, string text)
    {
        element.ToolTip = CreateToolTip(text);
        ToolTipService.SetInitialShowDelay(element, 300);
        ToolTipService.SetShowDuration(element, 8000);
    }

    private static ControlTemplate BuildToolTipTemplate()
    {
        var template = new ControlTemplate(typeof(ToolTip));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;
        return template;
    }

    // ------------------------------------------------------------------ 通用布局

    public static Border CreateCard(UIElement child, double padding = 18, double marginBottom = 14) => new()
    {
        Background = SurfaceBrush,
        BorderBrush = BorderBrush,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(padding),
        Margin = new Thickness(0, 0, 0, marginBottom),
        Child = child,
        SnapsToDevicePixels = true,
        UseLayoutRounding = true,
    };

    public static UIElement CreateSectionHeader(string title, string? subtitle = null)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new Border
        {
            Width = 4,
            Height = 16,
            CornerRadius = new CornerRadius(2),
            Background = AccentBrush,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center,
        });
        row.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 14.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        });
        stack.Children.Add(row);
        if (!string.IsNullOrEmpty(subtitle))
        {
            stack.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12,
                Foreground = MutedBrush,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18,
                Margin = new Thickness(12, 4, 0, 0),
            });
        }

        return stack;
    }

    public static ShapePath CreateIcon(string pathData, double size, Brush stroke, double thickness = 1.8)
    {
        return new ShapePath
        {
            Data = Geometry.Parse(pathData),
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = null,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true,
        };
    }

    public static TextBlock CreateText(string text, double fontSize = 13, Brush? foreground = null, FontWeight? weight = null) => new()
    {
        Text = text,
        FontFamily = FontFamily,
        FontSize = fontSize,
        Foreground = foreground ?? TextBrush,
        FontWeight = weight ?? FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap,
        SnapsToDevicePixels = true,
    };
}
