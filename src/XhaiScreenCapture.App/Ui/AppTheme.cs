using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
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
/// v0.7 Windows 11 Fluent 视觉主题（浅色窗体 + 深色浮层）：
/// 色板、圆角（按钮/输入框 4、卡片 8）、主/次按钮、焦点强调线输入框、胶囊 ToggleSwitch、
/// 侧边导航选中态、深色 Fluent ToolTip / 右键菜单；界面字体仍由 <see cref="ApplyFontSource"/> 全局切换并广播 FontChanged。
/// </summary>
internal static class AppTheme
{
    // ---- Windows 11 Fluent 浅色色板 ----
    public static readonly Color WindowBackgroundColor = Color.FromRgb(0xF3, 0xF3, 0xF3);
    public static readonly Color SurfaceColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
    public static readonly Color SurfaceMutedColor = Color.FromRgb(0xF9, 0xF9, 0xF9);
    public static readonly Color BorderColor = Color.FromRgb(0xE5, 0xE5, 0xE5);
    public static readonly Color BorderStrongColor = Color.FromRgb(0xD1, 0xD1, 0xD1);
    public static readonly Color BorderBottomColor = Color.FromRgb(0xB5, 0xB5, 0xB5);
    public static readonly Color TextColor = Color.FromRgb(0x1A, 0x1A, 0x1A);
    public static readonly Color TextSecondaryColor = Color.FromRgb(0x5D, 0x5D, 0x5D);
    public static readonly Color TextMutedColor = Color.FromRgb(0x6E, 0x6E, 0x6E);
    public static readonly Color AccentColor = Color.FromRgb(0x00, 0x5F, 0xB8);
    public static readonly Color AccentHoverColor = Color.FromRgb(0x00, 0x67, 0xC0);
    public static readonly Color AccentPressedColor = Color.FromRgb(0x00, 0x3E, 0x92);
    public static readonly Color AccentSoftColor = Color.FromRgb(0xE8, 0xF1, 0xFB);
    public static readonly Color FocusRingColor = Color.FromRgb(0x00, 0x5F, 0xB8);
    public static readonly Color DangerColor = Color.FromRgb(0xC4, 0x2B, 0x1C);
    public static readonly Color DangerHoverColor = Color.FromRgb(0xA8, 0x26, 0x1A);
    public static readonly Color DangerPressedColor = Color.FromRgb(0x8A, 0x1F, 0x16);
    public static readonly Color DangerSoftColor = Color.FromRgb(0xFD, 0xF2, 0xF1);
    public static readonly Color DangerBorderColor = Color.FromRgb(0xF1, 0xC4, 0xBF);
    public static readonly Color SuccessColor = Color.FromRgb(0x0F, 0x7B, 0x0F);
    public static readonly Color SuccessSoftColor = Color.FromRgb(0xF1, 0xFA, 0xF1);
    public static readonly Color SuccessBorderColor = Color.FromRgb(0xC7, 0xE8, 0xC7);
    public static readonly Color WarningColor = Color.FromRgb(0x9D, 0x5D, 0x00);
    public static readonly Color WarningSoftColor = Color.FromRgb(0xFF, 0xF9, 0xE5);
    public static readonly Color WarningBorderColor = Color.FromRgb(0xF5, 0xDD, 0x9A);
    public static readonly Color NeutralHoverColor = Color.FromRgb(0xF5, 0xF5, 0xF5);
    public static readonly Color NeutralPressedColor = Color.FromRgb(0xEB, 0xEB, 0xEB);

    // ---- Windows 11 Fluent 深色浮层色板（标题/工具栏/放大镜/HUD/菜单/Tooltip） ----
    public static readonly Color DarkPanelColor = Color.FromRgb(0x20, 0x20, 0x20);
    public static readonly Color DarkSurfaceColor = Color.FromRgb(0x2B, 0x2B, 0x2B);
    public static readonly Color DarkBorderColor = Color.FromRgb(0x3A, 0x3A, 0x3A);
    public static readonly Color DarkAccentColor = Color.FromRgb(0x60, 0xCD, 0xFF);
    public static readonly Color OverlayAccentColor = Color.FromRgb(0x4C, 0xC2, 0xFF);
    public static readonly Color OnDarkTextColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
    public static readonly Color OnDarkMutedColor = Color.FromRgb(0xC5, 0xC5, 0xC5);

    public static readonly SolidColorBrush WindowBackgroundBrush = FrozenBrush(0xFF, WindowBackgroundColor);
    public static readonly SolidColorBrush WindowBackgroundMicaBrush = FrozenBrush(0xCC, WindowBackgroundColor);
    public static readonly SolidColorBrush SurfaceBrush = FrozenBrush(0xFF, SurfaceColor);
    public static readonly SolidColorBrush SurfaceMutedBrush = FrozenBrush(0xFF, SurfaceMutedColor);
    public static readonly SolidColorBrush BorderBrush = FrozenBrush(0xFF, BorderColor);
    public static readonly SolidColorBrush BorderStrongBrush = FrozenBrush(0xFF, BorderStrongColor);
    public static readonly SolidColorBrush BorderBottomBrush = FrozenBrush(0xFF, BorderBottomColor);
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
    public static readonly SolidColorBrush DarkPanelTranslucentBrush = FrozenBrush(0xF2, DarkPanelColor);
    public static readonly SolidColorBrush DarkSurfaceBrush = FrozenBrush(0xFF, DarkSurfaceColor);
    public static readonly SolidColorBrush DarkBorderBrush = FrozenBrush(0xFF, DarkBorderColor);
    public static readonly SolidColorBrush DarkAccentBrush = FrozenBrush(0xFF, DarkAccentColor);
    public static readonly SolidColorBrush OverlayAccentBrush = FrozenBrush(0xFF, OverlayAccentColor);
    public static readonly SolidColorBrush OnDarkTextBrush = FrozenBrush(0xFF, OnDarkTextColor);
    public static readonly SolidColorBrush OnDarkMutedBrush = FrozenBrush(0xFF, OnDarkMutedColor);
    public static readonly SolidColorBrush DarkButtonBrush = FrozenBrush(0xFF, 0x2B, 0x2B, 0x2B);
    public static readonly SolidColorBrush DarkButtonHoverBrush = FrozenBrush(0xFF, 0x33, 0x33, 0x33);
    public static readonly SolidColorBrush DarkButtonPressedBrush = FrozenBrush(0xFF, 0x3D, 0x3D, 0x3D);
    public static readonly SolidColorBrush OnDarkAccentTextBrush = FrozenBrush(0xFF, 0x00, 0x1A, 0x2B);
    public static readonly SolidColorBrush HoverOverlayBrush = FrozenBrush(0x1A, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush PressedOverlayBrush = FrozenBrush(0x2E, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush SelectedDarkBrush = FrozenBrush(0xFF, DarkAccentColor);
    public static readonly SolidColorBrush NeutralHoverBrush = FrozenBrush(0xFF, NeutralHoverColor);
    public static readonly SolidColorBrush NeutralPressedBrush = FrozenBrush(0xFF, NeutralPressedColor);

    private static readonly Dictionary<AppButtonKind, ControlTemplate> ButtonTemplates = new();
    private static readonly ControlTemplate CheckBoxTemplate = BuildCheckBoxTemplate();
    private static readonly ControlTemplate ToggleSwitchTemplate = BuildToggleSwitchTemplate();
    private static readonly ControlTemplate TextBoxTemplate = BuildTextBoxTemplate(dark: false);
    private static readonly ControlTemplate DarkTextBoxTemplate = BuildTextBoxTemplate(dark: true);
    private static readonly ControlTemplate ToolTipTemplate = BuildToolTipTemplate();
    private static readonly ControlTemplate NavigationButtonTemplate = BuildNavigationButtonTemplate();
    private static readonly ControlTemplate DarkContextMenuTemplate = BuildDarkContextMenuTemplate();
    private static readonly ControlTemplate DarkMenuItemTemplate = BuildDarkMenuItemTemplate();
    private static readonly ControlTemplate DarkSeparatorTemplate = BuildDarkSeparatorTemplate();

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
            SnapsToDevicePixels = true,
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
        Brush pressedBorder;
        switch (kind)
        {
            case AppButtonKind.Primary:
                hoverBackground = AccentHoverBrush;
                pressedBackground = AccentPressedBrush;
                hoverBorder = AccentHoverBrush;
                pressedBorder = AccentPressedBrush;
                break;
            case AppButtonKind.Danger:
                hoverBackground = DangerHoverBrush;
                pressedBackground = DangerPressedBrush;
                hoverBorder = DangerHoverBrush;
                pressedBorder = DangerPressedBrush;
                break;
            case AppButtonKind.Ghost:
                hoverBackground = NeutralHoverBrush;
                pressedBackground = NeutralPressedBrush;
                hoverBorder = BorderBrush;
                pressedBorder = BorderBrush;
                break;
            default:
                hoverBackground = FrozenBrush(0xFF, 0xF9, 0xF9, 0xF9);
                pressedBackground = FrozenBrush(0xFF, 0xF0, 0xF0, 0xF0);
                hoverBorder = BorderStrongBrush;
                pressedBorder = BorderStrongBrush;
                break;
        }

        var template = new ControlTemplate(typeof(Button));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        root.AppendChild(border);

        if (kind == AppButtonKind.Secondary)
        {
            // Win11 Fluent 次按钮：白底细边 + 底边加深。
            var bottomLine = new FrameworkElementFactory(typeof(Border)) { Name = "bottomLine" };
            bottomLine.SetValue(FrameworkElement.HeightProperty, 1.0);
            bottomLine.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
            bottomLine.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 2, 0));
            bottomLine.SetValue(Border.BackgroundProperty, BorderBottomBrush);
            bottomLine.SetValue(UIElement.IsHitTestVisibleProperty, false);
            root.AppendChild(bottomLine);
        }

        template.VisualTree = root;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, hoverBackground) { TargetName = "border" });
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, hoverBorder) { TargetName = "border" });
        template.Triggers.Add(hover);

        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, pressedBackground) { TargetName = "border" });
        pressed.Setters.Add(new Setter(Border.BorderBrushProperty, pressedBorder) { TargetName = "border" });
        template.Triggers.Add(pressed);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, FocusRingBrush) { TargetName = "border" });
        template.Triggers.Add(focused);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.4));
        template.Triggers.Add(disabled);

        return template;
    }

    // ------------------------------------------------------------------ 侧边导航

    public static Button CreateNavigationButton(string text, string iconPath, string automationName)
    {
        var icon = CreateIcon(iconPath, 17, TextBrush, 1.7);
        icon.Margin = new Thickness(0, 0, 10, 0);
        icon.VerticalAlignment = VerticalAlignment.Center;
        icon.SetBinding(ShapePath.StrokeProperty, new Binding(nameof(Control.Foreground))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1),
        });

        var label = new TextBlock
        {
            Text = text,
            FontFamily = FontFamily,
            FontSize = 13.5,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        label.SetBinding(TextBlock.ForegroundProperty, new Binding(nameof(Control.Foreground))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1),
        });
        label.SetBinding(TextBlock.FontWeightProperty, new Binding(nameof(Control.FontWeight))
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1),
        });

        var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(icon);
        content.Children.Add(label);

        var button = new Button
        {
            Content = content,
            Height = 40,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(14, 0, 10, 0),
            Margin = new Thickness(6, 1, 6, 1),
            FontFamily = FontFamily,
            FontSize = 13.5,
            Foreground = TextBrush,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Template = NavigationButtonTemplate,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            SnapsToDevicePixels = true,
        };
        System.Windows.Automation.AutomationProperties.SetName(button, automationName);
        return button;
    }

    public static void SetNavigationActive(Button button, bool active)
    {
        button.Tag = active ? "active" : null;
        button.Foreground = active ? AccentBrush : TextBrush;
        button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
    }

    private static ControlTemplate BuildNavigationButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 0, 0));
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        root.AppendChild(border);

        var indicator = new FrameworkElementFactory(typeof(Border)) { Name = "indicator" };
        indicator.SetValue(FrameworkElement.WidthProperty, 3.0);
        indicator.SetValue(FrameworkElement.HeightProperty, 18.0);
        indicator.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        indicator.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        indicator.SetValue(Border.CornerRadiusProperty, new CornerRadius(1.5));
        indicator.SetValue(Border.BackgroundProperty, AccentBrush);
        indicator.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        root.AppendChild(indicator);

        template.VisualTree = root;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, NeutralHoverBrush) { TargetName = "border" });
        template.Triggers.Add(hover);

        var active = new Trigger { Property = FrameworkElement.TagProperty, Value = "active" };
        active.Setters.Add(new Setter(Border.BackgroundProperty, AccentSoftBrush) { TargetName = "border" });
        active.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible) { TargetName = "indicator" });
        template.Triggers.Add(active);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
        template.Triggers.Add(disabled);

        return template;
    }

    // ------------------------------------------------------------------ 复选框 / 胶囊 ToggleSwitch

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
        box.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        box.SetValue(Border.BackgroundProperty, SurfaceBrush);
        box.SetValue(Border.BorderBrushProperty, BorderStrongBrush);
        box.SetValue(Border.BorderThicknessProperty, new Thickness(1));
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
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
        template.Triggers.Add(disabled);

        return template;
    }

    /// <summary>Win11 Fluent 胶囊开关：保持 CheckBox 控件类型与 UIA TogglePattern / AutomationProperties.Name 不变。</summary>
    public static void StyleToggleSwitch(CheckBox box, double fontSize = 13)
    {
        box.FontFamily = FontFamily;
        box.FontSize = fontSize;
        box.Foreground = TextBrush;
        box.Template = ToggleSwitchTemplate;
        box.Cursor = Cursors.Hand;
        box.FocusVisualStyle = null;
        box.VerticalContentAlignment = VerticalAlignment.Center;
        box.SnapsToDevicePixels = true;
    }

    private static ControlTemplate BuildToggleSwitchTemplate()
    {
        var template = new ControlTemplate(typeof(CheckBox));

        var track = new FrameworkElementFactory(typeof(Border)) { Name = "track" };
        track.SetValue(FrameworkElement.WidthProperty, 40.0);
        track.SetValue(FrameworkElement.HeightProperty, 20.0);
        track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        track.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        track.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        track.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        track.SetValue(Border.BorderBrushProperty, FrozenBrush(0xFF, 0x8A, 0x8A, 0x8A));
        track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        track.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var thumb = new FrameworkElementFactory(typeof(Border)) { Name = "thumb" };
        thumb.SetValue(FrameworkElement.WidthProperty, 12.0);
        thumb.SetValue(FrameworkElement.HeightProperty, 12.0);
        thumb.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        thumb.SetValue(Border.BackgroundProperty, FrozenBrush(0xFF, 0x5D, 0x5D, 0x5D));
        thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        thumb.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 0, 0));
        track.AppendChild(thumb);

        var content = new FrameworkElementFactory(typeof(ContentPresenter)) { Name = "content" };
        content.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        content.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        content.SetValue(FrameworkElement.MarginProperty, new Thickness(12, 0, 0, 0));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        content.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        content.SetValue(TextElement.FontFamilyProperty, new TemplateBindingExtension(Control.FontFamilyProperty));
        content.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));

        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panel.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);
        track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        panel.AppendChild(track);
        panel.AppendChild(content);
        template.VisualTree = panel;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, FrozenBrush(0xFF, 0x5D, 0x5D, 0x5D)) { TargetName = "track" });
        template.Triggers.Add(hover);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, FocusRingBrush) { TargetName = "track" });
        template.Triggers.Add(focused);

        var isChecked = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        isChecked.Setters.Add(new Setter(Border.BackgroundProperty, AccentBrush) { TargetName = "track" });
        isChecked.Setters.Add(new Setter(Border.BorderBrushProperty, AccentBrush) { TargetName = "track" });
        isChecked.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right) { TargetName = "thumb" });
        isChecked.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0)) { TargetName = "thumb" });
        isChecked.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.White) { TargetName = "thumb" });
        template.Triggers.Add(isChecked);

        var checkedHover = new MultiTrigger();
        checkedHover.Conditions.Add(new Condition(UIElement.IsMouseOverProperty, true));
        checkedHover.Conditions.Add(new Condition(ToggleButton.IsCheckedProperty, true));
        checkedHover.Setters.Add(new Setter(Border.BackgroundProperty, AccentHoverBrush) { TargetName = "track" });
        checkedHover.Setters.Add(new Setter(Border.BorderBrushProperty, AccentHoverBrush) { TargetName = "track" });
        template.Triggers.Add(checkedHover);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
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

    /// <summary>覆盖层/深色浮层专用 Fluent 输入框（焦点强调线使用 Win11 深色强调色 #60CDFF）。</summary>
    public static void StyleDarkTextBox(TextBox box, bool multiline = false)
    {
        box.FontFamily = FontFamily;
        box.FontSize = 13;
        box.Foreground = OnDarkTextBrush;
        box.Background = DarkPanelTranslucentBrush;
        box.BorderBrush = DarkBorderBrush;
        box.BorderThickness = new Thickness(1);
        box.Padding = multiline ? new Thickness(12, 10, 12, 10) : new Thickness(8, 0, 8, 0);
        box.CaretBrush = Brushes.White;
        box.SelectionBrush = AppTheme.FrozenBrush(0x66, OverlayAccentColor);
        box.Template = DarkTextBoxTemplate;
        box.FocusVisualStyle = null;
        box.SnapsToDevicePixels = true;
        if (!multiline)
        {
            box.VerticalContentAlignment = VerticalAlignment.Center;
        }
    }

    private static ControlTemplate BuildTextBoxTemplate(bool dark)
    {
        var template = new ControlTemplate(typeof(TextBox));
        var root = new FrameworkElementFactory(typeof(Grid));
        root.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(dark ? 6 : 4));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var scroll = new FrameworkElementFactory(typeof(ScrollViewer)) { Name = "PART_ContentHost" };
        scroll.SetValue(ScrollViewer.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        scroll.SetValue(FrameworkElement.FocusableProperty, false);
        border.AppendChild(scroll);
        root.AppendChild(border);

        var focusLine = new FrameworkElementFactory(typeof(Border)) { Name = "focusLine" };
        focusLine.SetValue(FrameworkElement.HeightProperty, 2.0);
        focusLine.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        focusLine.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 2, 0));
        focusLine.SetValue(Border.CornerRadiusProperty, new CornerRadius(1));
        focusLine.SetValue(Border.BackgroundProperty, dark ? DarkAccentBrush : AccentBrush);
        focusLine.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        focusLine.SetValue(UIElement.IsHitTestVisibleProperty, false);
        root.AppendChild(focusLine);
        template.VisualTree = root;

        if (!dark)
        {
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BorderBrushProperty, FrozenBrush(0xFF, 0x9A, 0x9A, 0x9A)) { TargetName = "border" });
            template.Triggers.Add(hover);
        }

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, dark ? DarkAccentBrush : AccentBrush) { TargetName = "border" });
        focused.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible) { TargetName = "focusLine" });
        template.Triggers.Add(focused);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5) { TargetName = "border" });
        if (!dark)
        {
            disabled.Setters.Add(new Setter(Border.BackgroundProperty, SurfaceMutedBrush) { TargetName = "border" });
        }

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
        Padding = new Thickness(8, 5, 8, 5),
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
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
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

    // ------------------------------------------------------------------ 深色 Fluent 右键菜单

    public static void ApplyDarkContextMenuStyle(ContextMenu menu)
    {
        menu.Background = DarkPanelBrush;
        menu.Foreground = OnDarkTextBrush;
        menu.BorderBrush = DarkBorderBrush;
        menu.BorderThickness = new Thickness(1);
        menu.Padding = new Thickness(4);
        menu.Template = DarkContextMenuTemplate;
        menu.HasDropShadow = true;
        menu.FontFamily = FontFamily;
        menu.FontSize = 13;
    }

    public static void StyleDarkMenuItem(MenuItem item)
    {
        item.Foreground = OnDarkTextBrush;
        item.FontFamily = FontFamily;
        item.FontSize = 13;
        item.Padding = new Thickness(10, 6, 18, 6);
        item.Template = DarkMenuItemTemplate;
        item.FocusVisualStyle = null;
    }

    public static void StyleDarkSeparator(Separator separator)
    {
        separator.Template = DarkSeparatorTemplate;
        separator.Margin = new Thickness(4, 3, 4, 3);
    }

    private static ControlTemplate BuildDarkContextMenuTemplate()
    {
        var template = new ControlTemplate(typeof(ContextMenu));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);
        border.SetValue(UIElement.EffectProperty, new DropShadowEffect { BlurRadius = 18, ShadowDepth = 3, Direction = 270, Opacity = 0.35, Color = Colors.Black });
        var presenter = new FrameworkElementFactory(typeof(ItemsPresenter));
        presenter.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        border.AppendChild(presenter);
        template.VisualTree = border;
        return template;
    }

    private static ControlTemplate BuildDarkMenuItemTemplate()
    {
        var template = new ControlTemplate(typeof(MenuItem));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(HeaderedItemsControl.Header)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        presenter.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        presenter.SetValue(TextElement.FontFamilyProperty, new TemplateBindingExtension(Control.FontFamilyProperty));
        presenter.SetValue(TextElement.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var highlighted = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        highlighted.Setters.Add(new Setter(Border.BackgroundProperty, DarkSurfaceBrush) { TargetName = "border" });
        template.Triggers.Add(highlighted);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
        template.Triggers.Add(disabled);

        return template;
    }

    private static ControlTemplate BuildDarkSeparatorTemplate()
    {
        var template = new ControlTemplate(typeof(Separator));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(FrameworkElement.HeightProperty, 1.0);
        border.SetValue(Border.BackgroundProperty, DarkBorderBrush);
        border.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 6, 0));
        template.VisualTree = border;
        return template;
    }

    // ------------------------------------------------------------------ 通用布局

    public static Border CreateCard(UIElement child, double padding = 18, double marginBottom = 14) => new()
    {
        Background = SurfaceBrush,
        BorderBrush = BorderBrush,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(padding),
        Margin = new Thickness(0, 0, 0, marginBottom),
        Child = child,
        VerticalAlignment = VerticalAlignment.Top,
        SnapsToDevicePixels = true,
        UseLayoutRounding = true,
    };

    public static UIElement CreateSectionHeader(string title, string? subtitle = null)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new Border
        {
            Width = 3,
            Height = 16,
            CornerRadius = new CornerRadius(1.5),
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
                Margin = new Thickness(11, 4, 0, 0),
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
