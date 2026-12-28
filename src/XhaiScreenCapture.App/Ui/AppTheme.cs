using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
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
/// v0.8「风格 A · 精致浅色」视觉主题：
/// 浅蓝渐变底 + 白色圆角卡片（#E4ECF7 边框/柔和阴影）+ 蓝青渐变强调色 #2563EB→#0EA5E9；
/// 立体键帽、状态胶囊、胶囊 ToggleSwitch、带彩色图标块的侧边导航、Fluent 输入框与按钮；
/// 深色浮层（工具栏/HUD/ToolTip/右键菜单）保留深色面板与协调蓝青强调。界面字体仍由 ApplyFontSource 全局切换。
/// </summary>
internal static class AppTheme
{
    // ---- 风格 A 浅色色板 ----
    public static readonly Color WindowBackgroundColor = Color.FromRgb(0xF7, 0xFA, 0xFF);
    public static readonly Color WindowBackgroundEndColor = Color.FromRgb(0xEA, 0xF1, 0xFC);
    public static readonly Color SurfaceColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
    public static readonly Color SurfaceMutedColor = Color.FromRgb(0xF8, 0xFB, 0xFF);
    public static readonly Color BorderColor = Color.FromRgb(0xE2, 0xEA, 0xF6);
    public static readonly Color CardBorderColor = Color.FromRgb(0xE4, 0xEC, 0xF7);
    public static readonly Color BorderStrongColor = Color.FromRgb(0xD5, 0xE0, 0xEF);
    public static readonly Color BorderBottomColor = Color.FromRgb(0xC3, 0xD3, 0xE8);
    public static readonly Color TextColor = Color.FromRgb(0x0F, 0x17, 0x2A);
    public static readonly Color TextSecondaryColor = Color.FromRgb(0x33, 0x41, 0x55);
    public static readonly Color TextMutedColor = Color.FromRgb(0x64, 0x74, 0x8B);
    public static readonly Color AccentColor = Color.FromRgb(0x25, 0x63, 0xEB);
    public static readonly Color AccentHoverColor = Color.FromRgb(0x1D, 0x4E, 0xD8);
    public static readonly Color AccentPressedColor = Color.FromRgb(0x1E, 0x40, 0xAF);
    public static readonly Color AccentSoftColor = Color.FromRgb(0xE8, 0xF1, 0xFF);
    public static readonly Color AccentTextColor = Color.FromRgb(0x1D, 0x4E, 0xD8);
    public static readonly Color AccentEndColor = Color.FromRgb(0x0E, 0xA5, 0xE9);
    public static readonly Color FocusRingColor = Color.FromRgb(0x25, 0x63, 0xEB);
    public static readonly Color DangerColor = Color.FromRgb(0xDC, 0x26, 0x26);
    public static readonly Color DangerHoverColor = Color.FromRgb(0xB9, 0x1C, 0x1C);
    public static readonly Color DangerPressedColor = Color.FromRgb(0x99, 0x1B, 0x1B);
    public static readonly Color DangerSoftColor = Color.FromRgb(0xFE, 0xF2, 0xF2);
    public static readonly Color DangerBorderColor = Color.FromRgb(0xFE, 0xCA, 0xCA);
    public static readonly Color SuccessColor = Color.FromRgb(0x16, 0xA3, 0x4A);
    public static readonly Color SuccessSoftColor = Color.FromRgb(0xE9, 0xFB, 0xF0);
    public static readonly Color SuccessBorderColor = Color.FromRgb(0xBB, 0xF7, 0xD0);
    public static readonly Color WarningColor = Color.FromRgb(0xD9, 0x77, 0x06);
    public static readonly Color WarningSoftColor = Color.FromRgb(0xFF, 0xFB, 0xEB);
    public static readonly Color WarningBorderColor = Color.FromRgb(0xFD, 0xE6, 0x8A);
    public static readonly Color NeutralHoverColor = Color.FromRgb(0xEF, 0xF6, 0xFF);
    public static readonly Color NeutralPressedColor = Color.FromRgb(0xE2, 0xED, 0xFF);
    public static readonly Color ChipBackgroundColor = Color.FromRgb(0xF1, 0xF5, 0xFB);
    public static readonly Color ChipForegroundColor = Color.FromRgb(0x47, 0x55, 0x69);
    public static readonly Color KeyBackgroundColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
    public static readonly Color KeyBorderColor = Color.FromRgb(0xD4, 0xDF, 0xEF);
    public static readonly Color TileBackgroundColor = Color.FromRgb(0xEA, 0xF2, 0xFF);
    public static readonly Color NavHoverColor = Color.FromRgb(0xF1, 0xF6, 0xFE);

    // ---- 深色浮层（与风格 A 协调的蓝青强调） ----
    public static readonly Color DarkPanelColor = Color.FromRgb(0x20, 0x20, 0x20);
    public static readonly Color DarkSurfaceColor = Color.FromRgb(0x2B, 0x2B, 0x2B);
    public static readonly Color DarkBorderColor = Color.FromRgb(0x3A, 0x3A, 0x3A);
    public static readonly Color DarkAccentColor = Color.FromRgb(0x38, 0xBD, 0xF8);
    public static readonly Color OverlayAccentColor = Color.FromRgb(0x38, 0xBD, 0xF8);
    public static readonly Color OnDarkTextColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
    public static readonly Color OnDarkMutedColor = Color.FromRgb(0xC5, 0xC5, 0xC5);

    public static readonly SolidColorBrush WindowBackgroundBrush = FrozenBrush(0xFF, WindowBackgroundColor);
    public static readonly SolidColorBrush WindowBackgroundMicaBrush = WindowBackgroundBrush;
    public static readonly SolidColorBrush SurfaceBrush = FrozenBrush(0xFF, SurfaceColor);
    public static readonly SolidColorBrush SurfaceMutedBrush = FrozenBrush(0xFF, SurfaceMutedColor);
    public static readonly SolidColorBrush BorderBrush = FrozenBrush(0xFF, BorderColor);
    public static readonly SolidColorBrush CardBorderBrush = FrozenBrush(0xFF, CardBorderColor);
    public static readonly SolidColorBrush BorderStrongBrush = FrozenBrush(0xFF, BorderStrongColor);
    public static readonly SolidColorBrush BorderBottomBrush = FrozenBrush(0xFF, BorderBottomColor);
    public static readonly SolidColorBrush TextBrush = FrozenBrush(0xFF, TextColor);
    public static readonly SolidColorBrush TextSecondaryBrush = FrozenBrush(0xFF, TextSecondaryColor);
    public static readonly SolidColorBrush MutedBrush = FrozenBrush(0xFF, TextMutedColor);
    public static readonly SolidColorBrush AccentBrush = FrozenBrush(0xFF, AccentColor);
    public static readonly SolidColorBrush AccentHoverBrush = FrozenBrush(0xFF, AccentHoverColor);
    public static readonly SolidColorBrush AccentPressedBrush = FrozenBrush(0xFF, AccentPressedColor);
    public static readonly SolidColorBrush AccentSoftBrush = FrozenBrush(0xFF, AccentSoftColor);
    public static readonly SolidColorBrush AccentTextBrush = FrozenBrush(0xFF, AccentTextColor);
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
    public static readonly SolidColorBrush OnDarkAccentTextBrush = FrozenBrush(0xFF, 0x04, 0x1E, 0x33);
    public static readonly SolidColorBrush HoverOverlayBrush = FrozenBrush(0x1A, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush PressedOverlayBrush = FrozenBrush(0x2E, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush SelectedDarkBrush = FrozenBrush(0xFF, DarkAccentColor);
    public static readonly SolidColorBrush NeutralHoverBrush = FrozenBrush(0xFF, NeutralHoverColor);
    public static readonly SolidColorBrush NeutralPressedBrush = FrozenBrush(0xFF, NeutralPressedColor);
    public static readonly SolidColorBrush ChipBackgroundBrush = FrozenBrush(0xFF, ChipBackgroundColor);
    public static readonly SolidColorBrush ChipForegroundBrush = FrozenBrush(0xFF, ChipForegroundColor);
    public static readonly SolidColorBrush KeyBackgroundBrush = FrozenBrush(0xFF, KeyBackgroundColor);
    public static readonly SolidColorBrush KeyBorderBrush = FrozenBrush(0xFF, KeyBorderColor);
    public static readonly SolidColorBrush TileBackgroundBrush = FrozenBrush(0xFF, TileBackgroundColor);
    public static readonly SolidColorBrush NavHoverBrush = FrozenBrush(0xFF, NavHoverColor);
    public static readonly SolidColorBrush InputBorderBrush = BorderStrongBrush;

    public static readonly LinearGradientBrush WindowGradientBrush = CreateWindowGradient();
    public static readonly LinearGradientBrush AccentGradientBrush = CreateAccentGradient(0x25, 0x63, 0xEB, 0x0E, 0xA5, 0xE9);
    public static readonly LinearGradientBrush AccentGradientHoverBrush = CreateAccentGradient(0x1D, 0x4E, 0xD8, 0x02, 0x84, 0xC7);
    public static readonly LinearGradientBrush AccentGradientPressedBrush = CreateAccentGradient(0x1E, 0x40, 0xAF, 0x03, 0x69, 0xA1);
    public static readonly LinearGradientBrush NavActiveGradientBrush = CreateHorizontalGradient(0xE2, 0xED, 0xFF, 0xEF, 0xF6, 0xFF);
    public static readonly LinearGradientBrush FontPreviewGradientBrush = CreateVerticalGradient(0xF8, 0xFB, 0xFF, 0xF0, 0xF6, 0xFE);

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

    private static readonly DropShadowEffect PrimaryShadow = CreateFrozenShadow(0x25, 0x63, 0xEB, 0.30, 16, 5, 270);
    private static readonly DropShadowEffect CardShadow = CreateFrozenShadow(0x25, 0x63, 0xEB, 0.09, 24, 6, 270);
    private static readonly DropShadowEffect KeyShadow = CreateFrozenShadow(0xD4, 0xDF, 0xEF, 1.0, 0, 2, 270);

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

    private static LinearGradientBrush CreateWindowGradient()
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(0xF7, 0xFA, 0xFF),
            Color.FromRgb(0xEA, 0xF1, 0xFC),
            new Point(0.15, 0),
            new Point(0.85, 1));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateAccentGradient(byte r1, byte g1, byte b1, byte r2, byte g2, byte b2)
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(r1, g1, b1),
            Color.FromRgb(r2, g2, b2),
            new Point(0, 0),
            new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateHorizontalGradient(byte r1, byte g1, byte b1, byte r2, byte g2, byte b2)
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(r1, g1, b1),
            Color.FromRgb(r2, g2, b2),
            new Point(0, 0),
            new Point(1, 0));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateVerticalGradient(byte r1, byte g1, byte b1, byte r2, byte g2, byte b2)
    {
        var brush = new LinearGradientBrush(
            Color.FromRgb(r1, g1, b1),
            Color.FromRgb(r2, g2, b2),
            new Point(0, 0),
            new Point(0, 1));
        brush.Freeze();
        return brush;
    }

    private static DropShadowEffect CreateFrozenShadow(byte r, byte g, byte b, double opacity, double blur, double depth, double direction)
    {
        var effect = new DropShadowEffect
        {
            Color = Color.FromRgb(r, g, b),
            Opacity = opacity,
            BlurRadius = blur,
            ShadowDepth = depth,
            Direction = direction,
            RenderingBias = RenderingBias.Performance,
        };
        effect.Freeze();
        return effect;
    }

    // ------------------------------------------------------------------ 风格 A 窗口背景

    /// <summary>生成风格 A 的浅蓝渐变 + 蓝/青辉光窗口背景（作为窗口内容的最底层）。</summary>
    public static Grid CreateStyleABackdrop(UIElement? content = null)
    {
        var grid = new Grid { ClipToBounds = true, Background = WindowGradientBrush };
        var blueGlow = new Ellipse
        {
            Width = 760,
            Height = 420,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -170, -160, 0),
            IsHitTestVisible = false,
            Fill = CreateGlowBrush(0x25, 0x63, 0xEB, 0.16),
        };
        var cyanGlow = new Ellipse
        {
            Width = 560,
            Height = 340,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(-160, 0, 0, -170),
            IsHitTestVisible = false,
            Fill = CreateGlowBrush(0x0E, 0xA5, 0xE9, 0.10),
        };
        grid.Children.Add(blueGlow);
        grid.Children.Add(cyanGlow);
        if (content is not null)
        {
            grid.Children.Add(content);
        }

        return grid;
    }

    private static RadialGradientBrush CreateGlowBrush(byte r, byte g, byte b, double peakOpacity)
    {
        var brush = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5,
        };
        brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(peakOpacity * 255), r, g, b), 0.0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, r, g, b), 1.0));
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
            Padding = new Thickness(15, 0, 15, 0),
            FontFamily = FontFamily,
            FontSize = 12.5,
            FontWeight = kind == AppButtonKind.Primary ? FontWeights.SemiBold : FontWeights.Medium,
            Foreground = kind is AppButtonKind.Primary or AppButtonKind.Danger ? Brushes.White : TextSecondaryBrush,
            Background = kind switch
            {
                AppButtonKind.Primary => AccentGradientBrush,
                AppButtonKind.Danger => DangerBrush,
                AppButtonKind.Ghost => Brushes.Transparent,
                _ => SurfaceBrush,
            },
            BorderBrush = kind switch
            {
                AppButtonKind.Primary => Brushes.Transparent,
                AppButtonKind.Danger => Brushes.Transparent,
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
        if (kind == AppButtonKind.Primary)
        {
            button.Effect = PrimaryShadow;
        }

        if (kind == AppButtonKind.Ghost)
        {
            button.Foreground = AccentTextBrush;
        }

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
                hoverBackground = AccentGradientHoverBrush;
                pressedBackground = AccentGradientPressedBrush;
                hoverBorder = Brushes.Transparent;
                pressedBorder = Brushes.Transparent;
                break;
            case AppButtonKind.Danger:
                hoverBackground = DangerHoverBrush;
                pressedBackground = DangerPressedBrush;
                hoverBorder = Brushes.Transparent;
                pressedBorder = Brushes.Transparent;
                break;
            case AppButtonKind.Ghost:
                hoverBackground = NeutralHoverBrush;
                pressedBackground = NeutralPressedBrush;
                hoverBorder = Brushes.Transparent;
                pressedBorder = Brushes.Transparent;
                break;
            default:
                hoverBackground = FrozenBrush(0xFF, 0xF8, 0xFB, 0xFF);
                pressedBackground = FrozenBrush(0xFF, 0xEF, 0xF6, 0xFF);
                hoverBorder = FrozenBrush(0xFF, 0xC5, 0xD6, 0xEC);
                pressedBorder = FrozenBrush(0xFF, 0xB5, 0xCA, 0xE6);
                break;
        }

        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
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
        // v0.8 补充：侧栏导航图标改为简洁小图标（约 12 DIP，略小于 13 DIP 文字），不再使用彩色大色块。
        var icon = CreateIcon(iconPath, 12, AccentBrush, 1.55);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        icon.VerticalAlignment = VerticalAlignment.Center;
        icon.Width = 12;
        icon.Height = 12;

        var iconHost = new Grid
        {
            Width = 16,
            Height = 18,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { icon },
        };

        var label = new TextBlock
        {
            Text = text,
            FontFamily = FontFamily,
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(9, 0, 0, 0),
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
        content.Children.Add(iconHost);
        content.Children.Add(label);

        var button = new Button
        {
            Content = content,
            Height = 36,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(10, 0, 10, 0),
            Margin = new Thickness(0, 1, 0, 1),
            FontFamily = FontFamily,
            FontSize = 13,
            Foreground = TextSecondaryBrush,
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
        button.Foreground = active ? TextBrush : TextSecondaryBrush;
        button.FontWeight = active ? FontWeights.Bold : FontWeights.Normal;
    }

    private static ControlTemplate BuildNavigationButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, NavHoverBrush) { TargetName = "border" });
        template.Triggers.Add(hover);

        var active = new Trigger { Property = FrameworkElement.TagProperty, Value = "active" };
        active.Setters.Add(new Setter(Border.BackgroundProperty, NavActiveGradientBrush) { TargetName = "border" });
        template.Triggers.Add(active);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
        template.Triggers.Add(disabled);

        return template;
    }

    // ------------------------------------------------------------------ 立体键帽 / 图标块

    public static Border CreateKeycap(string text, double fontSize = 17, double height = 44, double minWidth = 52, double horizontalPadding = 16)
    {
        var label = new TextBlock
        {
            Text = text,
            FontFamily = FontFamily,
            FontSize = fontSize,
            FontWeight = FontWeights.Bold,
            Foreground = TextBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        return new Border
        {
            Background = KeyBackgroundBrush,
            BorderBrush = KeyBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(height >= 36 ? 11 : 6),
            MinWidth = minWidth,
            Height = height,
            Padding = new Thickness(horizontalPadding, 0, horizontalPadding, 0),
            Child = label,
            Effect = KeyShadow,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    public static Border CreateSmallKeycap(string text)
    {
        return new Border
        {
            Background = ChipBackgroundBrush,
            BorderBrush = InputBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(7, 1, 7, 2),
            Child = new TextBlock
            {
                Text = text,
                FontFamily = FontFamily,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = TextBrush,
            },
            SnapsToDevicePixels = true,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    public static Border CreateIconTile(string iconPath, double size = 34, double iconSize = 17)
    {
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size * 0.3),
            Background = TileBackgroundBrush,
            Child = CreateIcon(iconPath, iconSize, AccentBrush, 1.6),
            VerticalAlignment = VerticalAlignment.Top,
            SnapsToDevicePixels = true,
        };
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
        box.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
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

    /// <summary>风格 A 胶囊开关（CheckBox + UIA TogglePattern），未选中灰蓝、选中强调蓝、白色圆滑块。</summary>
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
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
        panel.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var track = new FrameworkElementFactory(typeof(Border)) { Name = "track" };
        track.SetValue(FrameworkElement.WidthProperty, 40.0);
        track.SetValue(FrameworkElement.HeightProperty, 22.0);
        track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        track.SetValue(Border.CornerRadiusProperty, new CornerRadius(11));
        track.SetValue(Border.BackgroundProperty, FrozenBrush(0xFF, 0xC9, 0xD5, 0xE5));
        track.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        track.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var thumb = new FrameworkElementFactory(typeof(Border)) { Name = "thumb" };
        thumb.SetValue(FrameworkElement.WidthProperty, 16.0);
        thumb.SetValue(FrameworkElement.HeightProperty, 16.0);
        thumb.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        thumb.SetValue(Border.BackgroundProperty, Brushes.White);
        thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        thumb.SetValue(FrameworkElement.MarginProperty, new Thickness(3, 0, 0, 0));
        track.AppendChild(thumb);
        panel.AppendChild(track);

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
        panel.AppendChild(content);
        template.VisualTree = panel;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, FrozenBrush(0xFF, 0xB8, 0xC7, 0xDB)) { TargetName = "track" });
        template.Triggers.Add(hover);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, FocusRingBrush) { TargetName = "track" });
        template.Triggers.Add(focused);

        var isChecked = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        isChecked.Setters.Add(new Setter(Border.BackgroundProperty, AccentBrush) { TargetName = "track" });
        isChecked.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right) { TargetName = "thumb" });
        isChecked.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, 3, 0)) { TargetName = "thumb" });
        template.Triggers.Add(isChecked);

        var checkedHover = new MultiTrigger();
        checkedHover.Conditions.Add(new Condition(UIElement.IsMouseOverProperty, true));
        checkedHover.Conditions.Add(new Condition(ToggleButton.IsCheckedProperty, true));
        checkedHover.Setters.Add(new Setter(Border.BackgroundProperty, AccentHoverBrush) { TargetName = "track" });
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
        box.FontSize = 12.5;
        box.Foreground = TextBrush;
        box.Background = SurfaceBrush;
        box.BorderBrush = InputBorderBrush;
        box.BorderThickness = new Thickness(1);
        box.Padding = multiline ? new Thickness(12, 10, 12, 10) : new Thickness(11, 0, 11, 0);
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

    /// <summary>覆盖层/深色浮层专用输入框（焦点强调线使用蓝青 #38BDF8）。</summary>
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
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(dark ? 6 : 9));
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
        focusLine.SetValue(FrameworkElement.MarginProperty, new Thickness(3, 0, 3, 0));
        focusLine.SetValue(Border.CornerRadiusProperty, new CornerRadius(1));
        focusLine.SetValue(Border.BackgroundProperty, dark ? DarkAccentBrush : AccentBrush);
        focusLine.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        focusLine.SetValue(UIElement.IsHitTestVisibleProperty, false);
        root.AppendChild(focusLine);
        template.VisualTree = root;

        if (!dark)
        {
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BorderBrushProperty, FrozenBrush(0xFF, 0xB8, 0xCD, 0xE8)) { TargetName = "border" });
            template.Triggers.Add(hover);
        }

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, dark ? DarkAccentBrush : AccentBrush) { TargetName = "border" });
        focused.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible) { TargetName = "focusLine" });
        template.Triggers.Add(focused);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.55) { TargetName = "border" });
        if (!dark)
        {
            disabled.Setters.Add(new Setter(Border.BackgroundProperty, FrozenBrush(0xFF, 0xF3, 0xF7, 0xFD)) { TargetName = "border" });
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

    // ------------------------------------------------------------------ 深色浮层右键菜单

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

    public static Border CreateCard(UIElement child, double padding = 16, double marginBottom = 12) => new()
    {
        Background = SurfaceBrush,
        BorderBrush = CardBorderBrush,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(14),
        Padding = new Thickness(padding),
        Margin = new Thickness(0, 0, 0, marginBottom),
        Child = child,
        VerticalAlignment = VerticalAlignment.Top,
        Effect = CardShadow,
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
            FontWeight = FontWeights.Bold,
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
