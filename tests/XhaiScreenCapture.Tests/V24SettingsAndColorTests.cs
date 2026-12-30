using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Tests;

/// <summary>v0.24 热键占用策略（纯逻辑）与事务跳过注册。</summary>
public class V24HotkeyOccupancyRulesTests
{
    private static readonly HotkeyGesture AltA = HotkeyGesture.Default;
    private static readonly HotkeyGesture CtrlAltP = HotkeyGesture.TryParse("Ctrl+Alt+P", out HotkeyGesture p, out _) ? p : throw new InvalidOperationException();
    private static readonly HotkeyGesture CtrlAltF = HotkeyGesture.TryParse("Ctrl+Alt+F", out HotkeyGesture f, out _) ? f : throw new InvalidOperationException();
    private static readonly HotkeyGesture CtrlAltG = HotkeyGesture.TryParse("Ctrl+Alt+G", out HotkeyGesture g, out _) ? g : throw new InvalidOperationException();

    [Fact]
    public void InitialUnavailableUnchanged_OnlyWhenUnregisteredUnchangedAndStillUnavailable()
    {
        Assert.True(HotkeyOccupancyRules.IsInitialUnavailableUnchanged(initialRegistered: false, CtrlAltP, CtrlAltP, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.IsInitialUnavailableUnchanged(initialRegistered: true, CtrlAltP, CtrlAltP, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.IsInitialUnavailableUnchanged(initialRegistered: false, CtrlAltP, CtrlAltP, probeAvailable: true));
        Assert.False(HotkeyOccupancyRules.IsInitialUnavailableUnchanged(initialRegistered: false, CtrlAltP, CtrlAltF, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.IsInitialUnavailableUnchanged(initialRegistered: false, null, CtrlAltP, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.IsInitialUnavailableUnchanged(initialRegistered: false, CtrlAltP, null, probeAvailable: false));
    }

    [Fact]
    public void OptionalAutoDisable_UnchangedUnavailable_OrCleared()
    {
        Assert.True(HotkeyOccupancyRules.ShouldAutoDisableUnavailableUnchanged(oldRegistered: false, CtrlAltP, CtrlAltP, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.ShouldAutoDisableUnavailableUnchanged(oldRegistered: false, CtrlAltP, CtrlAltP, probeAvailable: true));
        Assert.False(HotkeyOccupancyRules.ShouldAutoDisableUnavailableUnchanged(oldRegistered: true, CtrlAltP, CtrlAltP, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.ShouldAutoDisableUnavailableUnchanged(oldRegistered: false, CtrlAltP, CtrlAltF, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.ShouldAutoDisableUnavailableUnchanged(oldRegistered: false, null, null, probeAvailable: false));

        Assert.True(HotkeyOccupancyRules.ShouldAutoDisableCleared(oldRegistered: false, CtrlAltP, requestedGesture: null));
        Assert.False(HotkeyOccupancyRules.ShouldAutoDisableCleared(oldRegistered: true, CtrlAltP, requestedGesture: null));
        Assert.False(HotkeyOccupancyRules.ShouldAutoDisableCleared(oldRegistered: false, null, requestedGesture: null));
        Assert.False(HotkeyOccupancyRules.ShouldAutoDisableCleared(oldRegistered: false, CtrlAltP, CtrlAltF));
    }

    [Fact]
    public void PrimarySkipRegistration_OnlyWhenUnregisteredUnchangedAndUnavailable()
    {
        Assert.True(HotkeyOccupancyRules.ShouldSkipPrimaryRegistration(oldRegistered: false, AltA, AltA, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.ShouldSkipPrimaryRegistration(oldRegistered: false, AltA, AltA, probeAvailable: true));
        Assert.False(HotkeyOccupancyRules.ShouldSkipPrimaryRegistration(oldRegistered: true, AltA, AltA, probeAvailable: false));
        Assert.False(HotkeyOccupancyRules.ShouldSkipPrimaryRegistration(oldRegistered: false, AltA, CtrlAltF, probeAvailable: false));
    }

    [Fact]
    public void BuildTransition_SkipRegister_OmitsSlotFromRegisterOrder_ButKeepsRollbackAndOtherChanges()
    {
        // 主热键 Alt+A 未注册成功且被占用：跳过注册；新增固定区域热键 Ctrl+Alt+G（旧值 null）。
        HotkeySetTransition transition = HotkeySetRules.BuildTransition(
            AltA, false,
            CtrlAltF, true,
            null, false,
            null, false,
            null, false,
            null, false,
            null, false,
            AltA,
            CtrlAltF,
            CtrlAltG,
            null,
            null,
            null,
            null,
            skipRegister: new[] { HotkeySlot.Primary });

        Assert.True(transition.AnyValueChanged);
        Assert.Equal(new[] { HotkeySlot.Fullscreen }, transition.UnregisterOrder);
        Assert.Equal(
            new[]
            {
                new HotkeyRegistrationTarget(HotkeySlot.Fullscreen, CtrlAltF),
                new HotkeyRegistrationTarget(HotkeySlot.FixedRegion, CtrlAltG),
            },
            transition.RegisterOrder);
        Assert.DoesNotContain(transition.RegisterOrder, target => target.Slot == HotkeySlot.Primary);
        Assert.Equal(new[] { new HotkeyRegistrationTarget(HotkeySlot.Fullscreen, CtrlAltF) }, transition.RollbackRegisterOrder);
    }

    [Fact]
    public void BuildTransition_WithoutSkipRegister_StillIncludesUnchangedPrimaryWhenAnotherSlotChanges()
    {
        HotkeySetTransition transition = HotkeySetRules.BuildTransition(
            AltA, false,
            CtrlAltF, true,
            null, false,
            null, false,
            null, false,
            null, false,
            null, false,
            AltA,
            CtrlAltF,
            CtrlAltG,
            null,
            null,
            null,
            null);
        Assert.Equal(
            new[] { HotkeySlot.Primary, HotkeySlot.Fullscreen, HotkeySlot.FixedRegion },
            transition.RegisterOrder.Select(target => target.Slot).ToArray());
    }

    [Fact]
    public void BuildTransition_AllValuesUnchanged_ReturnsNoWorkEvenWithSkipRegister()
    {
        HotkeySetTransition transition = HotkeySetRules.BuildTransition(
            AltA, false,
            CtrlAltF, true,
            null, false,
            null, false,
            null, false,
            null, false,
            null, false,
            AltA,
            CtrlAltF,
            null,
            null,
            null,
            null,
            null,
            skipRegister: new[] { HotkeySlot.Primary });
        Assert.False(transition.AnyValueChanged);
        Assert.Empty(transition.UnregisterOrder);
        Assert.Empty(transition.RegisterOrder);
        Assert.Empty(transition.RollbackRegisterOrder);
    }
}

/// <summary>v0.24 颜色换算 / HEX 校验 / 自定义颜色设置编解码。</summary>
public class V24ColorRulesTests
{
    [Fact]
    public void Hsv_RoundTripsPaletteAndArbitraryColors()
    {
        RgbColor[] colors =
        {
            RgbColor.Red, RgbColor.Yellow, RgbColor.Green, RgbColor.Blue, RgbColor.White,
            new(0, 0, 0), new(128, 128, 128), new(0x7C, 0x3A, 0xED), new(0x12, 0x34, 0x56), new(0xFF, 0x80, 0x00),
        };
        foreach (RgbColor color in colors)
        {
            HsvColor hsv = HsvColor.FromRgb(color);
            Assert.InRange(hsv.Hue, 0, 360);
            Assert.InRange(hsv.Saturation, 0, 1);
            Assert.InRange(hsv.Value, 0, 1);
            Assert.Equal(color, hsv.ToRgb());
        }
    }

    [Fact]
    public void Hsv_Primaries_HaveExpectedHue()
    {
        Assert.Equal(0, HsvColor.FromRgb(new RgbColor(255, 0, 0)).Hue, 3);
        Assert.Equal(120, HsvColor.FromRgb(new RgbColor(0, 255, 0)).Hue, 3);
        Assert.Equal(240, HsvColor.FromRgb(new RgbColor(0, 0, 255)).Hue, 3);
        Assert.Equal(0, HsvColor.FromRgb(new RgbColor(0, 0, 0)).Saturation, 3);
        Assert.Equal(0, HsvColor.FromRgb(RgbColor.White).Saturation, 3);
        Assert.Equal(1, HsvColor.FromRgb(RgbColor.White).Value, 3);
        // 越界/负色相/越界 S/V 自动钳制，不抛异常。
        Assert.Equal(new RgbColor(0, 0, 0), new HsvColor(-30, 2, 0).ToRgb());
        Assert.Equal(RgbColor.White, new HsvColor(400, -1, 5).ToRgb());
    }

    [Theory]
    [InlineData("#7C3AED", "#7C3AED", 0x7C, 0x3A, 0xED)]
    [InlineData("7c3aed", "#7C3AED", 0x7C, 0x3A, 0xED)]
    [InlineData("  #ff0080  ", "#FF0080", 0xFF, 0x00, 0x80)]
    [InlineData("#000000", "#000000", 0, 0, 0)]
    [InlineData("#ffffff", "#FFFFFF", 255, 255, 255)]
    public void Hex_TryNormalize_AcceptsAndStandardizes(string raw, string expected, byte r, byte g, byte b)
    {
        Assert.True(ColorHexRules.TryNormalize(raw, out string normalized, out RgbColor color));
        Assert.Equal(expected, normalized);
        Assert.Equal(new RgbColor(r, g, b), color);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("#12345G")]
    [InlineData("#GGGGGG")]
    [InlineData("red")]
    [InlineData("##123456")]
    public void Hex_TryNormalize_RejectsInvalid(string? raw)
    {
        Assert.False(ColorHexRules.TryNormalize(raw, out string normalized, out _));
        Assert.Equal(string.Empty, normalized);
    }

    [Theory]
    [InlineData("0", true, 0)]
    [InlineData("255", true, 255)]
    [InlineData(" 128 ", true, 128)]
    [InlineData("-1", false, 0)]
    [InlineData("256", false, 0)]
    [InlineData("abc", false, 0)]
    [InlineData("", false, 0)]
    public void RgbComponent_Validation(string raw, bool expected, byte expectedValue)
    {
        Assert.Equal(expected, ColorHexRules.TryParseRgbComponent(raw, out byte value));
        if (expected)
        {
            Assert.Equal(expectedValue, value);
        }
    }

    [Fact]
    public void CustomColor_DefaultsAndInvalidFallback()
    {
        Assert.Equal("#7C3AED", CustomColorRules.DefaultCustomColorHex);
        Assert.Equal(new RgbColor(0x7C, 0x3A, 0xED), CustomColorRules.DefaultCustomColor);
        Assert.True(CustomColorRules.TryNormalizeCustomColor("#abcdef", out string normalized));
        Assert.Equal("#ABCDEF", normalized);
        Assert.False(CustomColorRules.TryNormalizeCustomColor("not-a-color", out normalized));
        Assert.Equal("#7C3AED", normalized);
        Assert.Equal(CustomColorRules.DefaultCustomColor, CustomColorRules.ParseCustomColor("oops"));
        Assert.Equal(new RgbColor(1, 2, 3), CustomColorRules.ParseCustomColor("#010203"));
    }

    [Fact]
    public void RecentColors_NormalizeDedupTrimAndCapAtFive()
    {
        Assert.True(CustomColorRules.TryNormalizeRecentColors("", out string empty));
        Assert.Equal(string.Empty, empty);
        Assert.True(CustomColorRules.TryNormalizeRecentColors("#7c3aed, #7C3AED, #010203,#040506,#070809,#0A0B0C,#0D0E0F", out string normalized));
        Assert.Equal("#7C3AED,#010203,#040506,#070809,#0A0B0C", normalized);
        Assert.False(CustomColorRules.TryNormalizeRecentColors("#7C3AED,bad", out normalized));
        Assert.Equal(string.Empty, normalized);
        Assert.False(CustomColorRules.TryNormalizeRecentColors("#12345", out normalized));
        Assert.Equal(string.Empty, normalized);

        RgbColor[] parsed = CustomColorRules.ParseRecentColors("#7c3aed,#010203").ToArray();
        Assert.Equal(new[] { new RgbColor(0x7C, 0x3A, 0xED), new RgbColor(1, 2, 3) }, parsed);
        Assert.Empty(CustomColorRules.ParseRecentColors("bad"));
    }

    [Fact]
    public void AddRecent_PutsNewColorFirst_DedupesAndKeepsFive()
    {
        var existing = new[]
        {
            new RgbColor(1, 1, 1), new RgbColor(2, 2, 2), new RgbColor(3, 3, 3), new RgbColor(4, 4, 4), new RgbColor(5, 5, 5),
        };
        IReadOnlyList<RgbColor> updated = CustomColorRules.AddRecent(existing, new RgbColor(9, 9, 9));
        Assert.Equal(5, updated.Count);
        Assert.Equal(new RgbColor(9, 9, 9), updated[0]);
        Assert.Equal(new[] { new RgbColor(9, 9, 9), new RgbColor(1, 1, 1), new RgbColor(2, 2, 2), new RgbColor(3, 3, 3), new RgbColor(4, 4, 4) }, updated);
        IReadOnlyList<RgbColor> moved = CustomColorRules.AddRecent(existing, new RgbColor(3, 3, 3));
        Assert.Equal(new RgbColor(3, 3, 3), moved[0]);
        Assert.Equal(5, moved.Count);
        Assert.Single(moved, color => color == new RgbColor(3, 3, 3));
        Assert.Equal("#090909,#010101,#020202,#030303,#040404", CustomColorRules.FormatRecentColors(updated));
    }

    [Fact]
    public void Settings_DefaultCustomColorFields_AreBackwardCompatible()
    {
        Assert.Equal("#7C3AED", AppSettings.Default.CustomColor);
        Assert.Equal(string.Empty, AppSettings.Default.RecentCustomColors);

        // v0.23 旧配置（无 customColor / recentCustomColors）读取时使用默认值且不产生警告。
        SettingsParseResult legacy = SettingsCodec.Parse("{\"settingsVersion\":2,\"hotkey\":\"Alt+A\",\"themeMode\":\"dark\"}");
        Assert.Empty(legacy.Warnings);
        Assert.Equal("#7C3AED", legacy.Settings.CustomColor);
        Assert.Equal(string.Empty, legacy.Settings.RecentCustomColors);
        Assert.Equal(XhaiScreenCapture.Core.Ui.ThemeMode.Dark, legacy.Settings.ThemeMode);
    }

    [Fact]
    public void Settings_ParseAndSerialize_CustomColorAndRecentColors_RoundTrip()
    {
        string json = "{\"settingsVersion\":2,\"customColor\":\"#a1b2c3\",\"recentCustomColors\":\"#a1b2c3,#010203,#A1B2C3\"}";
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal("#A1B2C3", parsed.Settings.CustomColor);
        Assert.Equal("#A1B2C3,#010203", parsed.Settings.RecentCustomColors);

        string serialized = SettingsCodec.Serialize(parsed.Settings with { CustomColor = "#0a0b0c", RecentCustomColors = "#0A0B0C,#112233" });
        Assert.Contains("\"customColor\": \"#0A0B0C\"", serialized);
        Assert.Contains("\"recentCustomColors\": \"#0A0B0C,#112233\"", serialized);
        SettingsParseResult reparsed = SettingsCodec.Parse(serialized);
        Assert.Equal("#0A0B0C", reparsed.Settings.CustomColor);
        Assert.Equal("#0A0B0C,#112233", reparsed.Settings.RecentCustomColors);
    }

    [Fact]
    public void Settings_InvalidCustomColor_FallsBackWithWarning()
    {
        SettingsParseResult parsed = SettingsCodec.Parse("{\"settingsVersion\":2,\"customColor\":\"purple\",\"recentCustomColors\":\"#7C3AED,oops\"}");
        Assert.Equal("#7C3AED", parsed.Settings.CustomColor);
        Assert.Equal(string.Empty, parsed.Settings.RecentCustomColors);
        Assert.Contains(parsed.Warnings, w => w.Contains("customColor", StringComparison.Ordinal));
        Assert.Contains(parsed.Warnings, w => w.Contains("recentCustomColors", StringComparison.Ordinal));

        SettingsParseResult wrongType = SettingsCodec.Parse("{\"settingsVersion\":2,\"customColor\":123,\"recentCustomColors\":[\"#010203\"]}");
        Assert.Equal("#7C3AED", wrongType.Settings.CustomColor);
        Assert.Equal(string.Empty, wrongType.Settings.RecentCustomColors);
        Assert.Equal(2, wrongType.Warnings.Count);
    }

    [Fact]
    public void Settings_Serialize_InvalidCustomColor_WritesSafeDefaults()
    {
        string serialized = SettingsCodec.Serialize(AppSettings.Default with { CustomColor = "bad", RecentCustomColors = "#GGGGGG" });
        Assert.Contains("\"customColor\": \"#7C3AED\"", serialized);
        Assert.Contains("\"recentCustomColors\": \"\"", serialized);
        SettingsParseResult parsed = SettingsCodec.Parse(serialized);
        Assert.Empty(parsed.Warnings);
        Assert.Equal("#7C3AED", parsed.Settings.CustomColor);
        Assert.Equal(string.Empty, parsed.Settings.RecentCustomColors);
    }

    [Fact]
    public void CaptureOptions_FromSettings_CarriesCustomColorAndCallback()
    {
        var settings = AppSettings.Default with { CustomColor = "#123456", RecentCustomColors = "#123456,#ABCDEF" };
        bool invoked = false;
        CaptureOptions options = CaptureOptions.FromSettings(settings, (color, recent) =>
        {
            invoked = true;
            Assert.Equal(new RgbColor(0x12, 0x34, 0x56), color);
            Assert.Equal(2, recent.Count);
        });
        Assert.Equal(new RgbColor(0x12, 0x34, 0x56), options.CustomColor);
        Assert.Equal(new[] { new RgbColor(0x12, 0x34, 0x56), new RgbColor(0xAB, 0xCD, 0xEF) }, options.RecentCustomColors);
        Assert.NotNull(options.OnCustomColorChanged);
        options.OnCustomColorChanged!(options.CustomColor, options.RecentCustomColors);
        Assert.True(invoked);

        CaptureOptions fallback = CaptureOptions.FromSettings(AppSettings.Default with { CustomColor = "bad", RecentCustomColors = "bad" });
        Assert.Equal(CustomColorRules.DefaultCustomColor, fallback.CustomColor);
        Assert.Empty(fallback.RecentCustomColors);
        Assert.Null(fallback.OnCustomColorChanged);
    }

    [Fact]
    public void Localization_CustomColorKeys_TranslateToEnglish()
    {
        UiLanguage previous = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.Equal("Custom", Loc.T("自定义"));
            Assert.Equal("Color Custom", Loc.T("颜色 自定义"));
            Assert.Equal("Custom color", Loc.T("自定义颜色"));
            Assert.Equal("Hue", Loc.T("色相"));
            Assert.Equal("Saturation", Loc.T("饱和度"));
            Assert.Equal("Value", Loc.T("明度"));
            Assert.Equal("Recent color 1 #7C3AED", Loc.F($"最近颜色 {1} {"#7C3AED"}"));
            Assert.Equal("Invalid HEX color: enter #RRGGBB (e.g. #7C3AED)", Loc.F($"HEX 颜色格式无效：请输入 #RRGGBB（如 {"#7C3AED"}）"));
        }
        finally
        {
            Loc.SetLanguage(previous);
        }
    }
}

/// <summary>v0.24 工具栏自定义颜色按钮与 6 色同组（WPF 真实控件）。</summary>
[Collection("WpfSta")]
public class V24ToolbarCustomColorTests
{
    private readonly WpfStaFixture _wpf;

    public V24ToolbarCustomColorTests(WpfStaFixture wpf)
    {
        _wpf = wpf;
    }

    private static DependencyObject? Find(DependencyObject node, Func<DependencyObject, bool> predicate)
    {
        if (predicate(node))
        {
            return node;
        }

        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int i = 0; i < count; i++)
        {
            DependencyObject? found = Find(VisualTreeHelper.GetChild(node, i), predicate);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    [Fact]
    public void Toolbar_HasCustomColorButtonInColorGroup_AfterFiveColors_ClickRaisesEvent_AndSelectedStateUpdates()
    {
        _wpf.Run(() =>
        {
            var toolbar = new ToolbarControl();
            toolbar.SetShowLabels(true);
            toolbar.MaxWidth = 1680;
            toolbar.Measure(new Size(1680, double.PositiveInfinity));
            double width = Math.Min(1680, toolbar.DesiredSize.Width);
            double height = toolbar.DesiredSize.Height;
            toolbar.Width = width;
            toolbar.Height = height;
            toolbar.Measure(new Size(width, double.PositiveInfinity));
            toolbar.Arrange(new Rect(0, 0, width, height));
            toolbar.UpdateLayout();

            Button? custom = Find(toolbar, d => d is Button b && AutomationProperties.GetName(b) == "颜色 自定义") as Button;
            Assert.NotNull(custom);
            Button? white = Find(toolbar, d => d is Button b && AutomationProperties.GetName(b) == "颜色 白") as Button;
            Button? widths = Find(toolbar, d => d is Button b && AutomationProperties.GetName(b) == "线宽 细") as Button;
            Assert.NotNull(white);
            Assert.NotNull(widths);
            Point customPos = custom!.TransformToAncestor(toolbar).Transform(new Point(0, 0));
            Point whitePos = white!.TransformToAncestor(toolbar).Transform(new Point(0, 0));
            Point widthsPos = widths!.TransformToAncestor(toolbar).Transform(new Point(0, 0));
            // 自定义在白色之后、线宽组之前，且与 5 色同一行（同组不拆行）。
            Assert.Equal(whitePos.Y, customPos.Y, 1);
            Assert.Equal(widthsPos.Y, customPos.Y, 1);
            Assert.True(customPos.X > whitePos.X);
            Assert.True(customPos.X < widthsPos.X);

            Assert.Equal(CustomColorRules.DefaultCustomColor, toolbar.CustomColor);
            RgbColor chosen = new(0x12, 0xAB, 0xCD);
            toolbar.SetCustomColor(chosen);
            Assert.Equal(chosen, toolbar.CustomColor);
            Assert.Equal("#12ABCD", AutomationProperties.GetHelpText(custom));

            bool clicked = false;
            toolbar.CustomColorClicked += () => clicked = true;
            custom.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            Assert.True(clicked);

            // 选中态：customSelected=true 时按钮获得强调边框（厚度 2），false 时恢复 1。
            toolbar.UpdateState(ToolKind.Rectangle, chosen, StrokeWidthTier.Medium, canUndo: false, canRedo: false, customSelected: true);
            Assert.Equal(2, custom.BorderThickness.Left, 3);
            toolbar.UpdateState(ToolKind.Rectangle, RgbColor.Red, StrokeWidthTier.Medium, canUndo: false, canRedo: false, customSelected: false);
            Assert.Equal(1, custom.BorderThickness.Left, 3);

            // 边界：自定义色数值恰与预设红相同且处于自定义选中态时，只高亮自定义按钮，避免与预设红双高亮。
            Button? red = Find(toolbar, d => d is Button b && AutomationProperties.GetName(b) == "颜色 红") as Button;
            Assert.NotNull(red);
            toolbar.SetCustomColor(RgbColor.Red);
            toolbar.UpdateState(ToolKind.Rectangle, RgbColor.Red, StrokeWidthTier.Medium, canUndo: false, canRedo: false, customSelected: true);
            Assert.Equal(2, custom.BorderThickness.Left, 3);
            Assert.Equal(1, red!.BorderThickness.Left, 3);
            toolbar.UpdateState(ToolKind.Rectangle, RgbColor.Red, StrokeWidthTier.Medium, canUndo: false, canRedo: false, customSelected: false);
            Assert.Equal(2, red.BorderThickness.Left, 3);
            Assert.Equal(1, custom.BorderThickness.Left, 3);
        });
    }
}
