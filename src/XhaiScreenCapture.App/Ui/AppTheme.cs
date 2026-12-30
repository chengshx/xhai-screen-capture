using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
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
    // ---- 风格 A 浅色色板（Color 常量保留供参考；运行时主题通过下方可变画刷切换） ----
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

    // ---- 深色浮层（与风格 A 协调的蓝青强调；覆盖层/HUD/ToolTip/右键菜单在浅色与深色主题下保持深色） ----
    public static readonly Color DarkPanelColor = Color.FromRgb(0x20, 0x20, 0x20);
    public static readonly Color DarkSurfaceColor = Color.FromRgb(0x2B, 0x2B, 0x2B);
    public static readonly Color DarkBorderColor = Color.FromRgb(0x3A, 0x3A, 0x3A);
    public static readonly Color DarkAccentColor = Color.FromRgb(0x38, 0xBD, 0xF8);
    public static readonly Color OverlayAccentColor = Color.FromRgb(0x38, 0xBD, 0xF8);
    public static readonly Color OnDarkTextColor = Color.FromRgb(0xFF, 0xFF, 0xFF);
    public static readonly Color OnDarkMutedColor = Color.FromRgb(0xC5, 0xC5, 0xC5);

    // ---- v0.20 可变主题画刷（不冻结；ApplyTheme 修改 Color 即可让所有引用控件即时刷新） ----
    private static bool _themeApplied;
    public static bool IsDark { get; private set; }
    public static event Action? ThemeChanged;
    public static int DwmBorderColorRef { get; private set; } = 0x00F5E5D9;

    private static SolidColorBrush NewBrush(byte a, byte r, byte g, byte b) => new(Color.FromArgb(a, r, g, b));

    public static readonly SolidColorBrush WindowBackgroundBrush = NewBrush(0xFF, 0xF7, 0xFA, 0xFF);
    public static readonly SolidColorBrush WindowBackgroundMicaBrush = WindowBackgroundBrush;
    public static readonly SolidColorBrush SurfaceBrush = NewBrush(0xFF, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush SurfaceMutedBrush = NewBrush(0xFF, 0xF8, 0xFB, 0xFF);
    public static readonly SolidColorBrush BorderBrush = NewBrush(0xFF, 0xE2, 0xEA, 0xF6);
    public static readonly SolidColorBrush CardBorderBrush = NewBrush(0xFF, 0xE4, 0xEC, 0xF7);
    public static readonly SolidColorBrush BorderStrongBrush = NewBrush(0xFF, 0xD5, 0xE0, 0xEF);
    public static readonly SolidColorBrush BorderBottomBrush = NewBrush(0xFF, 0xC3, 0xD3, 0xE8);
    public static readonly SolidColorBrush TextBrush = NewBrush(0xFF, 0x0F, 0x17, 0x2A);
    public static readonly SolidColorBrush TextSecondaryBrush = NewBrush(0xFF, 0x33, 0x41, 0x55);
    public static readonly SolidColorBrush MutedBrush = NewBrush(0xFF, 0x64, 0x74, 0x8B);
    public static readonly SolidColorBrush AccentBrush = NewBrush(0xFF, 0x25, 0x63, 0xEB);
    public static readonly SolidColorBrush AccentHoverBrush = NewBrush(0xFF, 0x1D, 0x4E, 0xD8);
    public static readonly SolidColorBrush AccentPressedBrush = NewBrush(0xFF, 0x1E, 0x40, 0xAF);
    public static readonly SolidColorBrush AccentSoftBrush = NewBrush(0xFF, 0xE8, 0xF1, 0xFF);
    public static readonly SolidColorBrush AccentTextBrush = NewBrush(0xFF, 0x1D, 0x4E, 0xD8);
    public static readonly SolidColorBrush FocusRingBrush = NewBrush(0xFF, 0x25, 0x63, 0xEB);
    public static readonly SolidColorBrush DangerBrush = NewBrush(0xFF, 0xDC, 0x26, 0x26);
    public static readonly SolidColorBrush DangerHoverBrush = NewBrush(0xFF, 0xB9, 0x1C, 0x1C);
    public static readonly SolidColorBrush DangerPressedBrush = NewBrush(0xFF, 0x99, 0x1B, 0x1B);
    public static readonly SolidColorBrush DangerSoftBrush = NewBrush(0xFF, 0xFE, 0xF2, 0xF2);
    public static readonly SolidColorBrush DangerBorderBrush = NewBrush(0xFF, 0xFE, 0xCA, 0xCA);
    public static readonly SolidColorBrush SuccessBrush = NewBrush(0xFF, 0x16, 0xA3, 0x4A);
    public static readonly SolidColorBrush SuccessSoftBrush = NewBrush(0xFF, 0xE9, 0xFB, 0xF0);
    public static readonly SolidColorBrush SuccessBorderBrush = NewBrush(0xFF, 0xBB, 0xF7, 0xD0);
    public static readonly SolidColorBrush WarningBrush = NewBrush(0xFF, 0xD9, 0x77, 0x06);
    public static readonly SolidColorBrush WarningSoftBrush = NewBrush(0xFF, 0xFF, 0xFB, 0xEB);
    public static readonly SolidColorBrush WarningBorderBrush = NewBrush(0xFF, 0xFD, 0xE6, 0x8A);
    public static readonly SolidColorBrush NeutralHoverBrush = NewBrush(0xFF, 0xEF, 0xF6, 0xFF);
    public static readonly SolidColorBrush NeutralPressedBrush = NewBrush(0xFF, 0xE2, 0xED, 0xFF);
    public static readonly SolidColorBrush ChipBackgroundBrush = NewBrush(0xFF, 0xF1, 0xF5, 0xFB);
    public static readonly SolidColorBrush ChipForegroundBrush = NewBrush(0xFF, 0x47, 0x55, 0x69);
    public static readonly SolidColorBrush KeyBackgroundBrush = NewBrush(0xFF, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush KeyBorderBrush = NewBrush(0xFF, 0xD4, 0xDF, 0xEF);
    public static readonly SolidColorBrush TileBackgroundBrush = NewBrush(0xFF, 0xEA, 0xF2, 0xFF);
    public static readonly SolidColorBrush NavHoverBrush = NewBrush(0xFF, 0xF1, 0xF6, 0xFE);
    public static readonly SolidColorBrush InputBorderBrush = BorderStrongBrush;

    // v0.20 主题附加画刷（浅色值与原风格 A 保持一致）
    public static readonly SolidColorBrush TitleBarBackgroundBrush = NewBrush(0xC6, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush SidebarBackgroundBrush = NewBrush(0xA8, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush PreviewBorderBrush = NewBrush(0xFF, 0xDB, 0xE7, 0xF6);
    public static readonly SolidColorBrush AccentStatusBorderBrush = NewBrush(0xFF, 0xC7, 0xDD, 0xFB);
    public static readonly SolidColorBrush AccentBadgeBorderBrush = NewBrush(0x40, 0x25, 0x63, 0xEB);
    public static readonly SolidColorBrush DangerBadgeBorderBrush = NewBrush(0x40, 0xDC, 0x26, 0x26);
    public static readonly SolidColorBrush WarningBadgeBorderBrush = NewBrush(0x40, 0xD9, 0x77, 0x06);
    public static readonly SolidColorBrush SecondaryHoverBrush = NewBrush(0xFF, 0xF8, 0xFB, 0xFF);
    public static readonly SolidColorBrush SecondaryPressedBrush = NewBrush(0xFF, 0xEF, 0xF6, 0xFF);
    public static readonly SolidColorBrush SecondaryHoverBorderBrush = NewBrush(0xFF, 0xC5, 0xD6, 0xEC);
    public static readonly SolidColorBrush SecondaryPressedBorderBrush = NewBrush(0xFF, 0xB5, 0xCA, 0xE6);
    public static readonly SolidColorBrush ToggleTrackBrush = NewBrush(0xFF, 0xC9, 0xD5, 0xE5);
    public static readonly SolidColorBrush ToggleTrackHoverBrush = NewBrush(0xFF, 0xB8, 0xC7, 0xDB);
    public static readonly SolidColorBrush ToggleThumbBrush = NewBrush(0xFF, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush TextBoxHoverBorderBrush = NewBrush(0xFF, 0xB8, 0xCD, 0xE8);
    public static readonly SolidColorBrush TextBoxDisabledBrush = NewBrush(0xFF, 0xF3, 0xF7, 0xFD);
    public static readonly SolidColorBrush ScrollBarThumbBrush = NewBrush(0xFF, 0xC5, 0xD2, 0xE5);
    public static readonly SolidColorBrush ScrollBarThumbHoverBrush = NewBrush(0xFF, 0xA8, 0xBC, 0xD8);
    public static readonly SolidColorBrush ScrollBarTrackBrush = NewBrush(0x00, 0xFF, 0xFF, 0xFF);
    public static readonly SolidColorBrush CloseButtonHoverBrush = NewBrush(0xFF, 0xC4, 0x2B, 0x1C);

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

    public static readonly LinearGradientBrush WindowGradientBrush = CreateMutableGradient(new Point(0.15, 0), new Point(0.85, 1), 0xF7, 0xFA, 0xFF, 0xEA, 0xF1, 0xFC);
    public static readonly LinearGradientBrush AccentGradientBrush = CreateAccentGradient(0x25, 0x63, 0xEB, 0x0E, 0xA5, 0xE9);
    public static readonly LinearGradientBrush AccentGradientHoverBrush = CreateAccentGradient(0x1D, 0x4E, 0xD8, 0x02, 0x84, 0xC7);
    public static readonly LinearGradientBrush AccentGradientPressedBrush = CreateAccentGradient(0x1E, 0x40, 0xAF, 0x03, 0x69, 0xA1);
    public static readonly LinearGradientBrush NavActiveGradientBrush = CreateMutableGradient(new Point(0, 0), new Point(1, 0), 0xE2, 0xED, 0xFF, 0xEF, 0xF6, 0xFF);
    public static readonly LinearGradientBrush FontPreviewGradientBrush = CreateMutableGradient(new Point(0, 0), new Point(0, 1), 0xF8, 0xFB, 0xFF, 0xF0, 0xF6, 0xFE);
    private static readonly RadialGradientBrush BlueGlowBrush = CreateMutableGlowBrush(0x25, 0x63, 0xEB, 0.16);
    private static readonly RadialGradientBrush CyanGlowBrush = CreateMutableGlowBrush(0x0E, 0xA5, 0xE9, 0.10);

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
    private static readonly Style ScrollBarThemeStyle = BuildScrollBarStyle();
    private static readonly List<WeakReference<FrameworkElement>> ThemedScrollBarRoots = new();

    private static readonly DropShadowEffect PrimaryShadow = CreateThemeShadow(0x25, 0x63, 0xEB, 0.30, 16, 5, 270);
    private static readonly DropShadowEffect CardShadow = CreateThemeShadow(0x25, 0x63, 0xEB, 0.09, 24, 6, 270);
    private static readonly DropShadowEffect KeyShadow = CreateThemeShadow(0xD4, 0xDF, 0xEF, 1.0, 0, 2, 270);
    public static readonly DropShadowEffect HistoryCardShadow = CreateThemeShadow(0x25, 0x63, 0xEB, 0.10, 22, 5, 270);
    public static readonly DropShadowEffect DialogShadow = CreateThemeShadow(0x25, 0x63, 0xEB, 0.12, 24, 6, 270);
    public static readonly DropShadowEffect PopupShadow = CreateThemeShadow(0x25, 0x63, 0xEB, 0.18, 24, 6, 270);

    private static FontFamily _fontFamily = CreateFontFamily(UiFontResolver.DefaultFallbackSource);
    private static string _fontSource = UiFontResolver.DefaultFallbackSource;

    public static FontFamily FontFamily => _fontFamily;

    public static string FontSource => _fontSource;

    public static event Action? FontChanged;

    /// <summary>v0.24：字体族实际变更时携带旧/新字体族，供 Win11Window 统一刷新所有已打开窗口的显式字体引用。</summary>
    public static event Action<FontFamily, FontFamily>? FontFamilyChanged;

    public static void ApplyFontSource(string? source)
    {
        string clean = string.IsNullOrWhiteSpace(source) ? UiFontResolver.DefaultFallbackSource : source.Trim();
        FontFamily previousFamily = _fontFamily;
        _fontSource = clean;
        _fontFamily = CreateFontFamily(clean);
        if (!string.Equals(previousFamily.Source, _fontFamily.Source, StringComparison.OrdinalIgnoreCase))
        {
            FontFamilyChanged?.Invoke(previousFamily, _fontFamily);
        }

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

    /// <summary>v0.20 切换浅色/深色主题：原地更新全部可变画刷、渐变、阴影与滚动条画刷，已打开窗口即时刷新。</summary>
    public static void ApplyTheme(bool dark)
    {
        bool changed = !_themeApplied || IsDark != dark;
        _themeApplied = true;
        IsDark = dark;
        if (dark)
        {
            SetBrush(WindowBackgroundBrush, 0x0B, 0x12, 0x20);
            SetGradient(WindowGradientBrush, Color.FromRgb(0x0B, 0x12, 0x20), Color.FromRgb(0x12, 0x1C, 0x2E));
            SetBrush(SurfaceBrush, 0x13, 0x1D, 0x2E);
            SetBrush(SurfaceMutedBrush, 0x1A, 0x26, 0x3A);
            SetBrush(BorderBrush, 0x24, 0x33, 0x4A);
            SetBrush(CardBorderBrush, 0x2A, 0x3A, 0x52);
            SetBrush(BorderStrongBrush, 0x34, 0x46, 0x5F);
            SetBrush(BorderBottomBrush, 0x3D, 0x51, 0x6E);
            SetBrush(TextBrush, 0xF1, 0xF5, 0xF9);
            SetBrush(TextSecondaryBrush, 0xCB, 0xD5, 0xE1);
            SetBrush(MutedBrush, 0x94, 0xA3, 0xB8);
            SetBrush(AccentBrush, 0x3B, 0x82, 0xF6);
            SetBrush(AccentHoverBrush, 0x60, 0xA5, 0xFA);
            SetBrush(AccentPressedBrush, 0x25, 0x63, 0xEB);
            SetBrush(AccentSoftBrush, 0x1B, 0x33, 0x54);
            SetBrush(AccentTextBrush, 0x93, 0xC5, 0xFD);
            SetBrush(FocusRingBrush, 0x60, 0xA5, 0xFA);
            SetBrush(DangerBrush, 0xF8, 0x71, 0x71);
            SetBrush(DangerHoverBrush, 0xFC, 0xA5, 0xA5);
            SetBrush(DangerPressedBrush, 0xEF, 0x44, 0x44);
            SetBrush(DangerSoftBrush, 0x3A, 0x1E, 0x25);
            SetBrush(DangerBorderBrush, 0x7A, 0x33, 0x40);
            SetBrush(SuccessBrush, 0x34, 0xD3, 0x99);
            SetBrush(SuccessSoftBrush, 0x12, 0x35, 0x2A);
            SetBrush(SuccessBorderBrush, 0x23, 0x65, 0x4E);
            SetBrush(WarningBrush, 0xFB, 0xBF, 0x24);
            SetBrush(WarningSoftBrush, 0x3A, 0x2D, 0x15);
            SetBrush(WarningBorderBrush, 0x7A, 0x5B, 0x1F);
            SetBrush(NeutralHoverBrush, 0x1E, 0x29, 0x3B);
            SetBrush(NeutralPressedBrush, 0x27, 0x34, 0x49);
            SetBrush(ChipBackgroundBrush, 0x22, 0x30, 0x47);
            SetBrush(ChipForegroundBrush, 0xCB, 0xD5, 0xE1);
            SetBrush(KeyBackgroundBrush, 0x1B, 0x27, 0x40);
            SetBrush(KeyBorderBrush, 0x35, 0x46, 0x5F);
            SetBrush(TileBackgroundBrush, 0x1B, 0x33, 0x50);
            SetBrush(NavHoverBrush, 0x1E, 0x29, 0x3B);
            SetBrushA(TitleBarBackgroundBrush, 0xC6, 0x11, 0x1A, 0x2B);
            SetBrushA(SidebarBackgroundBrush, 0xB3, 0x0E, 0x17, 0x27);
            SetBrush(PreviewBorderBrush, 0x2C, 0x3C, 0x55);
            SetBrush(AccentStatusBorderBrush, 0x2D, 0x4D, 0x79);
            SetBrushA(AccentBadgeBorderBrush, 0x66, 0x60, 0xA5, 0xFA);
            SetBrushA(DangerBadgeBorderBrush, 0x66, 0xF8, 0x71, 0x71);
            SetBrushA(WarningBadgeBorderBrush, 0x66, 0xFB, 0xBF, 0x24);
            SetBrush(SecondaryHoverBrush, 0x1F, 0x2C, 0x42);
            SetBrush(SecondaryPressedBrush, 0x27, 0x36, 0x4F);
            SetBrush(SecondaryHoverBorderBrush, 0x3B, 0x51, 0x70);
            SetBrush(SecondaryPressedBorderBrush, 0x48, 0x61, 0x82);
            SetBrush(ToggleTrackBrush, 0x3A, 0x4A, 0x63);
            SetBrush(ToggleTrackHoverBrush, 0x4A, 0x5C, 0x78);
            SetBrush(ToggleThumbBrush, 0xF8, 0xFA, 0xFC);
            SetBrush(TextBoxHoverBorderBrush, 0x4B, 0x6A, 0x96);
            SetBrush(TextBoxDisabledBrush, 0x0F, 0x17, 0x26);
            SetBrush(ScrollBarThumbBrush, 0x44, 0x5A, 0x78);
            SetBrush(ScrollBarThumbHoverBrush, 0x5B, 0x77, 0x9C);
            SetBrush(CloseButtonHoverBrush, 0xB9, 0x1C, 0x1C);
            SetGradient(NavActiveGradientBrush, Color.FromRgb(0x1E, 0x3A, 0x5F), Color.FromRgb(0x17, 0x2B, 0x48));
            SetGradient(FontPreviewGradientBrush, Color.FromRgb(0x16, 0x24, 0x3A), Color.FromRgb(0x10, 0x1A, 0x2B));
            SetGlow(BlueGlowBrush, 0x25, 0x63, 0xEB, 0.30);
            SetGlow(CyanGlowBrush, 0x0E, 0xA5, 0xE9, 0.18);
            SetShadow(PrimaryShadow, Color.FromRgb(0x0B, 0x12, 0x20), 0.55);
            SetShadow(CardShadow, Colors.Black, 0.45);
            SetShadow(KeyShadow, Colors.Black, 0.55);
            SetShadow(HistoryCardShadow, Colors.Black, 0.45);
            SetShadow(DialogShadow, Colors.Black, 0.55);
            SetShadow(PopupShadow, Colors.Black, 0.55);
            DwmBorderColorRef = 0x00523A2A;
        }
        else
        {
            SetBrush(WindowBackgroundBrush, 0xF7, 0xFA, 0xFF);
            SetGradient(WindowGradientBrush, Color.FromRgb(0xF7, 0xFA, 0xFF), Color.FromRgb(0xEA, 0xF1, 0xFC));
            SetBrush(SurfaceBrush, 0xFF, 0xFF, 0xFF);
            SetBrush(SurfaceMutedBrush, 0xF8, 0xFB, 0xFF);
            SetBrush(BorderBrush, 0xE2, 0xEA, 0xF6);
            SetBrush(CardBorderBrush, 0xE4, 0xEC, 0xF7);
            SetBrush(BorderStrongBrush, 0xD5, 0xE0, 0xEF);
            SetBrush(BorderBottomBrush, 0xC3, 0xD3, 0xE8);
            SetBrush(TextBrush, 0x0F, 0x17, 0x2A);
            SetBrush(TextSecondaryBrush, 0x33, 0x41, 0x55);
            SetBrush(MutedBrush, 0x64, 0x74, 0x8B);
            SetBrush(AccentBrush, 0x25, 0x63, 0xEB);
            SetBrush(AccentHoverBrush, 0x1D, 0x4E, 0xD8);
            SetBrush(AccentPressedBrush, 0x1E, 0x40, 0xAF);
            SetBrush(AccentSoftBrush, 0xE8, 0xF1, 0xFF);
            SetBrush(AccentTextBrush, 0x1D, 0x4E, 0xD8);
            SetBrush(FocusRingBrush, 0x25, 0x63, 0xEB);
            SetBrush(DangerBrush, 0xDC, 0x26, 0x26);
            SetBrush(DangerHoverBrush, 0xB9, 0x1C, 0x1C);
            SetBrush(DangerPressedBrush, 0x99, 0x1B, 0x1B);
            SetBrush(DangerSoftBrush, 0xFE, 0xF2, 0xF2);
            SetBrush(DangerBorderBrush, 0xFE, 0xCA, 0xCA);
            SetBrush(SuccessBrush, 0x16, 0xA3, 0x4A);
            SetBrush(SuccessSoftBrush, 0xE9, 0xFB, 0xF0);
            SetBrush(SuccessBorderBrush, 0xBB, 0xF7, 0xD0);
            SetBrush(WarningBrush, 0xD9, 0x77, 0x06);
            SetBrush(WarningSoftBrush, 0xFF, 0xFB, 0xEB);
            SetBrush(WarningBorderBrush, 0xFD, 0xE6, 0x8A);
            SetBrush(NeutralHoverBrush, 0xEF, 0xF6, 0xFF);
            SetBrush(NeutralPressedBrush, 0xE2, 0xED, 0xFF);
            SetBrush(ChipBackgroundBrush, 0xF1, 0xF5, 0xFB);
            SetBrush(ChipForegroundBrush, 0x47, 0x55, 0x69);
            SetBrush(KeyBackgroundBrush, 0xFF, 0xFF, 0xFF);
            SetBrush(KeyBorderBrush, 0xD4, 0xDF, 0xEF);
            SetBrush(TileBackgroundBrush, 0xEA, 0xF2, 0xFF);
            SetBrush(NavHoverBrush, 0xF1, 0xF6, 0xFE);
            SetBrushA(TitleBarBackgroundBrush, 0xC6, 0xFF, 0xFF, 0xFF);
            SetBrushA(SidebarBackgroundBrush, 0xA8, 0xFF, 0xFF, 0xFF);
            SetBrush(PreviewBorderBrush, 0xDB, 0xE7, 0xF6);
            SetBrush(AccentStatusBorderBrush, 0xC7, 0xDD, 0xFB);
            SetBrushA(AccentBadgeBorderBrush, 0x40, 0x25, 0x63, 0xEB);
            SetBrushA(DangerBadgeBorderBrush, 0x40, 0xDC, 0x26, 0x26);
            SetBrushA(WarningBadgeBorderBrush, 0x40, 0xD9, 0x77, 0x06);
            SetBrush(SecondaryHoverBrush, 0xF8, 0xFB, 0xFF);
            SetBrush(SecondaryPressedBrush, 0xEF, 0xF6, 0xFF);
            SetBrush(SecondaryHoverBorderBrush, 0xC5, 0xD6, 0xEC);
            SetBrush(SecondaryPressedBorderBrush, 0xB5, 0xCA, 0xE6);
            SetBrush(ToggleTrackBrush, 0xC9, 0xD5, 0xE5);
            SetBrush(ToggleTrackHoverBrush, 0xB8, 0xC7, 0xDB);
            SetBrush(ToggleThumbBrush, 0xFF, 0xFF, 0xFF);
            SetBrush(TextBoxHoverBorderBrush, 0xB8, 0xCD, 0xE8);
            SetBrush(TextBoxDisabledBrush, 0xF3, 0xF7, 0xFD);
            SetBrush(ScrollBarThumbBrush, 0xC5, 0xD2, 0xE5);
            SetBrush(ScrollBarThumbHoverBrush, 0xA8, 0xBC, 0xD8);
            SetBrush(CloseButtonHoverBrush, 0xC4, 0x2B, 0x1C);
            SetGradient(NavActiveGradientBrush, Color.FromRgb(0xE2, 0xED, 0xFF), Color.FromRgb(0xEF, 0xF6, 0xFF));
            SetGradient(FontPreviewGradientBrush, Color.FromRgb(0xF8, 0xFB, 0xFF), Color.FromRgb(0xF0, 0xF6, 0xFE));
            SetGlow(BlueGlowBrush, 0x25, 0x63, 0xEB, 0.16);
            SetGlow(CyanGlowBrush, 0x0E, 0xA5, 0xE9, 0x10 / 100.0);
            SetShadow(PrimaryShadow, Color.FromRgb(0x25, 0x63, 0xEB), 0.30);
            SetShadow(CardShadow, Color.FromRgb(0x25, 0x63, 0xEB), 0.09);
            SetShadow(KeyShadow, Color.FromRgb(0xD4, 0xDF, 0xEF), 1.0);
            SetShadow(HistoryCardShadow, Color.FromRgb(0x25, 0x63, 0xEB), 0.10);
            SetShadow(DialogShadow, Color.FromRgb(0x25, 0x63, 0xEB), 0.12);
            SetShadow(PopupShadow, Color.FromRgb(0x25, 0x63, 0xEB), 0.18);
            DwmBorderColorRef = 0x00F5E5D9;
        }

        ThemePalette.Instance.Refresh();
        RefreshThemedScrollBars();

        if (changed)
        {
            ThemeChanged?.Invoke();
        }
    }

    private static void SetBrush(SolidColorBrush brush, byte r, byte g, byte b)
    {
        Color c = Color.FromRgb(r, g, b);
        if (brush.Color != c)
        {
            brush.Color = c;
        }
    }

    private static void SetBrushA(SolidColorBrush brush, byte a, byte r, byte g, byte b)
    {
        Color c = Color.FromArgb(a, r, g, b);
        if (brush.Color != c)
        {
            brush.Color = c;
        }
    }

    private static void SetStop(GradientStop stop, Color color)
    {
        if (stop.Color != color)
        {
            stop.Color = color;
        }
    }

    private static void SetGradient(LinearGradientBrush brush, Color start, Color end)
    {
        SetStop(brush.GradientStops[0], start);
        SetStop(brush.GradientStops[1], end);
    }

    private static void SetGlow(RadialGradientBrush brush, byte r, byte g, byte b, double peakOpacity)
    {
        byte alpha = (byte)Math.Clamp(Math.Round(peakOpacity * 255.0), 0, 255);
        SetStop(brush.GradientStops[0], Color.FromArgb(alpha, r, g, b));
        SetStop(brush.GradientStops[1], Color.FromArgb(0, r, g, b));
    }

    private static void SetShadow(DropShadowEffect effect, Color color, double opacity)
    {
        effect.Color = color;
        effect.Opacity = opacity;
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

    private static LinearGradientBrush CreateMutableGradient(Point start, Point end, byte r1, byte g1, byte b1, byte r2, byte g2, byte b2)
    {
        return new LinearGradientBrush(
            Color.FromRgb(r1, g1, b1),
            Color.FromRgb(r2, g2, b2),
            start,
            end);
    }

    private static RadialGradientBrush CreateMutableGlowBrush(byte r, byte g, byte b, double peakOpacity)
    {
        byte alpha = (byte)Math.Clamp(Math.Round(peakOpacity * 255.0), 0, 255);
        var brush = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.5, 0.5),
            RadiusX = 0.5,
            RadiusY = 0.5,
        };
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, r, g, b), 0.0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, r, g, b), 1.0));
        return brush;
    }

    private static DropShadowEffect CreateThemeShadow(byte r, byte g, byte b, double opacity, double blur, double depth, double direction)
    {
        return new DropShadowEffect
        {
            Color = Color.FromRgb(r, g, b),
            Opacity = opacity,
            BlurRadius = blur,
            ShadowDepth = depth,
            Direction = direction,
            RenderingBias = RenderingBias.Performance,
        };
    }

    // ------------------------------------------------------------------ 风格 A / 深色窗口背景

    /// <summary>生成风格 A 浅色或深色渐变 + 蓝/青辉光窗口背景（作为窗口内容的最底层；画刷随主题原地更新）。</summary>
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
            Fill = BlueGlowBrush,
        };
        var cyanGlow = new Ellipse
        {
            Width = 560,
            Height = 340,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(-160, 0, 0, -170),
            IsHitTestVisible = false,
            Fill = CyanGlowBrush,
        };
        grid.Children.Add(blueGlow);
        grid.Children.Add(cyanGlow);
        if (content is not null)
        {
            grid.Children.Add(content);
        }

        ApplyThemedScrollBars(grid);
        return grid;
    }

    /// <summary>为指定元素（如字体列表 Popup 内的 ListBox）添加主题化隐式 ScrollBar 样式。</summary>
    public static void ApplyThemedScrollBars(FrameworkElement element)
    {
        if (element.Resources.Contains(typeof(ScrollBar)))
        {
            return;
        }

        // 滚动条 Thumb 通过 DynamicResource 取画刷；模板会冻结该画刷，所以资源里放独立克隆，主题切换时替换资源值。
        element.Resources["ThemeScrollBarThumb"] = new SolidColorBrush(ScrollBarThumbBrush.Color);
        element.Resources["ThemeScrollBarThumbHover"] = new SolidColorBrush(ScrollBarThumbHoverBrush.Color);
        element.Resources["ThemeScrollBarTrack"] = new SolidColorBrush(ScrollBarTrackBrush.Color);
        element.Resources.Add(typeof(ScrollBar), ScrollBarThemeStyle);
        lock (ThemedScrollBarRoots)
        {
            ThemedScrollBarRoots.RemoveAll(item => !item.TryGetTarget(out _));
            ThemedScrollBarRoots.Add(new WeakReference<FrameworkElement>(element));
        }
    }

    private static void RefreshThemedScrollBars()
    {
        List<FrameworkElement> roots = new();
        lock (ThemedScrollBarRoots)
        {
            ThemedScrollBarRoots.RemoveAll(item => !item.TryGetTarget(out _));
            foreach (WeakReference<FrameworkElement> item in ThemedScrollBarRoots)
            {
                if (item.TryGetTarget(out FrameworkElement? root))
                {
                    roots.Add(root);
                }
            }
        }

        foreach (FrameworkElement root in roots)
        {
            try
            {
                root.Resources["ThemeScrollBarThumb"] = new SolidColorBrush(ScrollBarThumbBrush.Color);
                root.Resources["ThemeScrollBarThumbHover"] = new SolidColorBrush(ScrollBarThumbHoverBrush.Color);
                root.Resources["ThemeScrollBarTrack"] = new SolidColorBrush(ScrollBarTrackBrush.Color);
            }
            catch
            {
                // 忽略已销毁元素的资源刷新失败。
            }
        }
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

    /// <summary>
    /// v0.20 模板专用调色板：ControlTemplate 封存时会冻结其中直接引用的 Freezable 画刷，
    /// 因此模板内的动态画刷统一通过 Binding 到本单例属性（每次返回新画刷），主题切换时 Raise Refresh 通知全部绑定刷新。
    /// </summary>
    private sealed class ThemePalette : INotifyPropertyChanged
    {
        public static readonly ThemePalette Instance = new();

        private static Brush CloneBrush(Brush source) => source is SolidColorBrush solid
            ? new SolidColorBrush(solid.Color)
            : source;

        private static Brush CloneGradient(LinearGradientBrush source) => new LinearGradientBrush(
            source.GradientStops[0].Color,
            source.GradientStops[1].Color,
            source.StartPoint,
            source.EndPoint);

        public Brush Accent => CloneBrush(AccentBrush);
        public Brush AccentHover => CloneBrush(AccentHoverBrush);
        public Brush AccentSoft => CloneBrush(AccentSoftBrush);
        public Brush FocusRing => CloneBrush(FocusRingBrush);
        public Brush NavHover => CloneBrush(NavHoverBrush);
        public Brush NavActiveGradient => CloneGradient(NavActiveGradientBrush);
        public Brush SecondaryHover => CloneBrush(SecondaryHoverBrush);
        public Brush SecondaryPressed => CloneBrush(SecondaryPressedBrush);
        public Brush SecondaryHoverBorder => CloneBrush(SecondaryHoverBorderBrush);
        public Brush SecondaryPressedBorder => CloneBrush(SecondaryPressedBorderBrush);
        public Brush ToggleTrack => CloneBrush(ToggleTrackBrush);
        public Brush ToggleTrackHover => CloneBrush(ToggleTrackHoverBrush);
        public Brush ToggleThumb => CloneBrush(ToggleThumbBrush);
        public Brush TextBoxHoverBorder => CloneBrush(TextBoxHoverBorderBrush);
        public Brush TextBoxDisabled => CloneBrush(TextBoxDisabledBrush);
        public Brush Surface => CloneBrush(SurfaceBrush);
        public Brush SurfaceMuted => CloneBrush(SurfaceMutedBrush);
        public Brush Border => CloneBrush(BorderBrush);
        public Brush BorderStrong => CloneBrush(BorderStrongBrush);
        public Brush AccentGradientHover => CloneGradient(AccentGradientHoverBrush);
        public Brush AccentGradientPressed => CloneGradient(AccentGradientPressedBrush);
        public Brush DangerHover => CloneBrush(DangerHoverBrush);
        public Brush DangerPressed => CloneBrush(DangerPressedBrush);
        public Brush NeutralHover => CloneBrush(NeutralHoverBrush);
        public Brush NeutralPressed => CloneBrush(NeutralPressedBrush);
        public Brush CloseButtonHover => CloneBrush(CloseButtonHoverBrush);

        public event PropertyChangedEventHandler? PropertyChanged;

        public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    public static Binding ThemeBinding(string propertyName) =>
        new(propertyName) { Source = ThemePalette.Instance, Mode = BindingMode.OneWay };

    private static ControlTemplate BuildButtonTemplate(AppButtonKind kind)
    {
        object hoverBackground;
        object pressedBackground;
        object hoverBorder;
        object pressedBorder;
        switch (kind)
        {
            case AppButtonKind.Primary:
                hoverBackground = ThemeBinding("AccentGradientHover");
                pressedBackground = ThemeBinding("AccentGradientPressed");
                hoverBorder = Brushes.Transparent;
                pressedBorder = Brushes.Transparent;
                break;
            case AppButtonKind.Danger:
                hoverBackground = ThemeBinding("DangerHover");
                pressedBackground = ThemeBinding("DangerPressed");
                hoverBorder = Brushes.Transparent;
                pressedBorder = Brushes.Transparent;
                break;
            case AppButtonKind.Ghost:
                hoverBackground = ThemeBinding("NeutralHover");
                pressedBackground = ThemeBinding("NeutralPressed");
                hoverBorder = Brushes.Transparent;
                pressedBorder = Brushes.Transparent;
                break;
            default:
                hoverBackground = ThemeBinding("SecondaryHover");
                pressedBackground = ThemeBinding("SecondaryPressed");
                hoverBorder = ThemeBinding("SecondaryHoverBorder");
                pressedBorder = ThemeBinding("SecondaryPressedBorder");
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
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBinding("FocusRing")) { TargetName = "border" });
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
        hover.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBinding("NavHover")) { TargetName = "border" });
        template.Triggers.Add(hover);

        var active = new Trigger { Property = FrameworkElement.TagProperty, Value = "active" };
        active.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBinding("NavActiveGradient")) { TargetName = "border" });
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
        box.SetBinding(Border.BackgroundProperty, ThemeBinding("Surface"));
        box.SetBinding(Border.BorderBrushProperty, ThemeBinding("BorderStrong"));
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
        hover.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBinding("Accent")) { TargetName = "box" });
        template.Triggers.Add(hover);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBinding("Accent")) { TargetName = "box" });
        template.Triggers.Add(focused);

        var isChecked = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        isChecked.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBinding("Accent")) { TargetName = "box" });
        isChecked.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBinding("Accent")) { TargetName = "box" });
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
        track.SetBinding(Border.BackgroundProperty, ThemeBinding("ToggleTrack"));
        track.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        track.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var thumb = new FrameworkElementFactory(typeof(Border)) { Name = "thumb" };
        thumb.SetValue(FrameworkElement.WidthProperty, 16.0);
        thumb.SetValue(FrameworkElement.HeightProperty, 16.0);
        thumb.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        thumb.SetBinding(Border.BackgroundProperty, ThemeBinding("ToggleThumb"));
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
        hover.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBinding("ToggleTrackHover")) { TargetName = "track" });
        template.Triggers.Add(hover);

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBinding("FocusRing")) { TargetName = "track" });
        template.Triggers.Add(focused);

        var isChecked = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        isChecked.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBinding("Accent")) { TargetName = "track" });
        isChecked.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right) { TargetName = "thumb" });
        isChecked.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 0, 3, 0)) { TargetName = "thumb" });
        template.Triggers.Add(isChecked);

        var checkedHover = new MultiTrigger();
        checkedHover.Conditions.Add(new Condition(UIElement.IsMouseOverProperty, true));
        checkedHover.Conditions.Add(new Condition(ToggleButton.IsCheckedProperty, true));
        checkedHover.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBinding("AccentHover")) { TargetName = "track" });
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
        if (dark) { focusLine.SetValue(Border.BackgroundProperty, DarkAccentBrush); } else { focusLine.SetBinding(Border.BackgroundProperty, ThemeBinding("Accent")); }
        focusLine.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        focusLine.SetValue(UIElement.IsHitTestVisibleProperty, false);
        root.AppendChild(focusLine);
        template.VisualTree = root;

        if (!dark)
        {
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeBinding("TextBoxHoverBorder")) { TargetName = "border" });
            template.Triggers.Add(hover);
        }

        var focused = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focused.Setters.Add(new Setter(Border.BorderBrushProperty, dark ? DarkAccentBrush : ThemeBinding("Accent")) { TargetName = "border" });
        focused.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible) { TargetName = "focusLine" });
        template.Triggers.Add(focused);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.55) { TargetName = "border" });
        if (!dark)
        {
            disabled.Setters.Add(new Setter(Border.BackgroundProperty, ThemeBinding("TextBoxDisabled")) { TargetName = "border" });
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
    private static Style BuildScrollBarStyle()
    {
        const string xaml = """
<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="{x:Type ScrollBar}">
  <Setter Property="Background" Value="Transparent"/>
  <Setter Property="Width" Value="10"/>
  <Setter Property="MinWidth" Value="10"/>
  <Setter Property="Template">
    <Setter.Value>
      <ControlTemplate TargetType="{x:Type ScrollBar}">
        <Grid Background="Transparent">
          <Track Name="PART_Track" IsDirectionReversed="True" Orientation="{TemplateBinding Orientation}">
            <Track.DecreaseRepeatButton>
              <RepeatButton Command="{x:Static ScrollBar.PageUpCommand}" Opacity="0" Focusable="False" IsTabStop="False"/>
            </Track.DecreaseRepeatButton>
            <Track.Thumb>
              <Thumb MinHeight="24" MinWidth="24">
                <Thumb.Template>
                  <ControlTemplate TargetType="{x:Type Thumb}">
                    <Border CornerRadius="4" Margin="1" Background="{DynamicResource ThemeScrollBarThumb}"/>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
            <Track.IncreaseRepeatButton>
              <RepeatButton Command="{x:Static ScrollBar.PageDownCommand}" Opacity="0" Focusable="False" IsTabStop="False"/>
            </Track.IncreaseRepeatButton>
          </Track>
        </Grid>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
  <Style.Triggers>
    <Trigger Property="Orientation" Value="Horizontal">
      <Setter Property="Width" Value="Auto"/>
      <Setter Property="Height" Value="10"/>
      <Setter Property="MinHeight" Value="10"/>
    </Trigger>
  </Style.Triggers>
</Style>
""";
        return (Style)XamlReader.Parse(xaml);
    }

}
