using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Storage;
using ThemeMode = XhaiScreenCapture.Core.Ui.ThemeMode;
using ThemeModes = XhaiScreenCapture.Core.Ui.ThemeModes;

namespace XhaiScreenCapture.Tests;

public class V20ThemeModeTests
{
    [Fact]
    public void Defaults_ThemeMode_IsLight()
    {
        Assert.Equal(ThemeMode.Light, AppSettings.Default.ThemeMode);
        Assert.Equal(new[] { ThemeMode.Light, ThemeMode.Dark, ThemeMode.System }, ThemeModes.All);
    }

    [Fact]
    public void DisplayNames_MatchSpecification()
    {
        Assert.Equal("浅色", ThemeModes.GetDisplayName(ThemeMode.Light));
        Assert.Equal("深色", ThemeModes.GetDisplayName(ThemeMode.Dark));
        Assert.Equal("跟随系统", ThemeModes.GetDisplayName(ThemeMode.System));
    }

    [Theory]
    [InlineData("light", ThemeMode.Light)]
    [InlineData("LIGHT", ThemeMode.Light)]
    [InlineData(" light ", ThemeMode.Light)]
    [InlineData("dark", ThemeMode.Dark)]
    [InlineData("Dark", ThemeMode.Dark)]
    [InlineData("system", ThemeMode.System)]
    [InlineData("SYSTEM", ThemeMode.System)]
    public void TryParse_Valid_CaseInsensitiveAndTrimmed(string raw, ThemeMode expected)
    {
        Assert.True(ThemeModes.TryParse(raw, out ThemeMode mode));
        Assert.Equal(expected, mode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("auto")]
    [InlineData("0")]
    [InlineData("lightt")]
    public void TryParse_Invalid_ReturnsFalseAndLight(string? raw)
    {
        Assert.False(ThemeModes.TryParse(raw, out ThemeMode mode));
        Assert.Equal(ThemeMode.Light, mode);
    }

    [Theory]
    [InlineData("light", ThemeMode.Light)]
    [InlineData("dark", ThemeMode.Dark)]
    [InlineData("system", ThemeMode.System)]
    public void Parse_ValidThemeMode_Normalizes(string raw, ThemeMode expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "themeMode": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.ThemeMode);
    }

    [Theory]
    [InlineData("\"neon\"")]
    [InlineData("\"\"")]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_InvalidThemeMode_FallsBackToLightWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "themeMode": {{jsonValue}} }""");
        Assert.Equal(ThemeMode.Light, result.Settings.ThemeMode);
        Assert.Contains(result.Warnings, warning => warning.Contains("themeMode", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_LegacyV019WithoutThemeMode_UsesLightWithoutWarnings()
    {
        const string legacy = """
        {
          "settingsVersion": 2,
          "hotkey": "Alt+A",
          "uiFont": "等线",
          "saveFormat": "webp",
          "customCommandEnabled": true,
          "customCommand": "echo {file}",
          "imageHostEnabled": true,
          "imageHostUrl": "https://img.example.com/upload",
          "imageHostField": "image",
          "imageHostTrigger": "both"
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.Equal(ThemeMode.Light, result.Settings.ThemeMode);
        Assert.Equal(SaveFormat.Webp, result.Settings.SaveFormat);
        Assert.Equal(ImageHostTrigger.AfterSaveAndCopy, result.Settings.ImageHostTrigger);
    }

    [Theory]
    [InlineData(ThemeMode.Light, "light")]
    [InlineData(ThemeMode.Dark, "dark")]
    [InlineData(ThemeMode.System, "system")]
    public void SerializeAndParse_RoundTrip(ThemeMode mode, string expectedJsonValue)
    {
        AppSettings settings = AppSettings.Default with { ThemeMode = mode };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains($"\"themeMode\":\"{expectedJsonValue}\"", json.Replace(" ", string.Empty), StringComparison.Ordinal);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(mode, parsed.Settings.ThemeMode);
    }

    [Fact]
    public void Serialize_UndefinedThemeMode_WritesLight()
    {
        string json = SettingsCodec.Serialize(AppSettings.Default with { ThemeMode = (ThemeMode)99 });
        Assert.Contains("\"themeMode\":\"light\"", json.Replace(" ", string.Empty), StringComparison.Ordinal);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Equal(ThemeMode.Light, parsed.Settings.ThemeMode);
    }

    [Fact]
    public void ToSettingsValue_Unknown_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThemeModes.ToSettingsValue((ThemeMode)42));
    }
}

public class V20PortableStorageTests
{
    private const string ExeDir = @"C:\Portable\Xhai";
    private const string AppData = @"C:\Users\Tester\AppData\Roaming";
    private const string LocalAppData = @"C:\Users\Tester\AppData\Local";
    private const string TempDir = @"C:\Users\Tester\AppData\Local\Temp";

    [Fact]
    public void GetMarkerPath_IsPortableTxtInExeDirectory()
    {
        Assert.Equal(@"C:\Portable\Xhai\portable.txt", PortableStorage.GetMarkerPath(ExeDir));
        Assert.Equal("portable.txt", PortableStorage.PortableMarkerFileName);
        Assert.Equal("XhaiScreenCapture-data", PortableStorage.PortableDataDirectoryName);
    }

    [Fact]
    public void Resolve_WithoutMarker_UsesInstalledAppDataLocalAppDataAndTempPaths()
    {
        AppStoragePaths paths = PortableStorage.Resolve(ExeDir, AppData, LocalAppData, TempDir, _ => false);
        Assert.False(paths.IsPortable);
        Assert.Equal(@"C:\Users\Tester\AppData\Roaming\XhaiScreenCapture\settings.json", paths.SettingsPath);
        Assert.Equal(@"C:\Users\Tester\AppData\Local\XhaiScreenCapture", paths.RootDirectory);
        Assert.Equal(@"C:\Users\Tester\AppData\Local\XhaiScreenCapture", paths.LogDirectory);
        Assert.Equal(@"C:\Users\Tester\AppData\Local\XhaiScreenCapture\app.log", paths.LogPath);
        Assert.Equal(@"C:\Users\Tester\AppData\Local\XhaiScreenCapture\history", paths.HistoryDirectory);
        Assert.Equal(@"C:\Users\Tester\AppData\Local\XhaiScreenCapture\pins", paths.PinsDirectory);
        Assert.Equal(@"C:\Users\Tester\AppData\Local\Temp\XhaiScreenCapture\actions", paths.ActionsDirectory);
        Assert.DoesNotContain("XhaiScreenCapture-data", paths.SettingsPath, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Resolve_WithMarker_AllUserDataUnderExeSideDataDirectory()
    {
        string expectedRoot = @"C:\Portable\Xhai\XhaiScreenCapture-data";
        AppStoragePaths paths = PortableStorage.Resolve(
            ExeDir,
            AppData,
            LocalAppData,
            TempDir,
            path => string.Equals(path, @"C:\Portable\Xhai\portable.txt", StringComparison.OrdinalIgnoreCase));

        Assert.True(paths.IsPortable);
        Assert.Equal(expectedRoot, paths.RootDirectory);
        Assert.Equal(Path.Combine(expectedRoot, "settings.json"), paths.SettingsPath);
        Assert.Equal(expectedRoot, paths.LogDirectory);
        Assert.Equal(Path.Combine(expectedRoot, "app.log"), paths.LogPath);
        Assert.Equal(Path.Combine(expectedRoot, "history"), paths.HistoryDirectory);
        Assert.Equal(Path.Combine(expectedRoot, "pins"), paths.PinsDirectory);
        Assert.Equal(Path.Combine(expectedRoot, "actions"), paths.ActionsDirectory);

        foreach (string path in new[]
                 {
                     paths.SettingsPath, paths.LogDirectory, paths.LogPath,
                     paths.HistoryDirectory, paths.PinsDirectory, paths.ActionsDirectory,
                 })
        {
            Assert.StartsWith(expectedRoot, path, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("AppData", path, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Temp", path, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Resolve_NormalizesRelativeExeDirectory()
    {
        AppStoragePaths paths = PortableStorage.Resolve(
            "portable-app",
            AppData,
            LocalAppData,
            TempDir,
            path => path.EndsWith("portable-app\\portable.txt", StringComparison.OrdinalIgnoreCase));
        Assert.True(paths.IsPortable);
        Assert.Equal(Path.Combine(Path.GetFullPath("portable-app"), "XhaiScreenCapture-data"), paths.RootDirectory);
    }

    [Fact]
    public void Resolve_RealFileMarker_TogglesBehaviorForSameExeDirectory()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v20-portable-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            AppStoragePaths installed = PortableStorage.Resolve(dir, AppData, LocalAppData, TempDir);
            Assert.False(installed.IsPortable);

            File.WriteAllBytes(Path.Combine(dir, "portable.txt"), Array.Empty<byte>());
            AppStoragePaths portable = PortableStorage.Resolve(dir, AppData, LocalAppData, TempDir);
            Assert.True(portable.IsPortable);
            Assert.Equal(Path.Combine(dir, "XhaiScreenCapture-data"), portable.RootDirectory);
            Assert.Equal(Path.Combine(dir, "XhaiScreenCapture-data", "settings.json"), portable.SettingsPath);
            Assert.Equal(Path.Combine(dir, "XhaiScreenCapture-data", "app.log"), portable.LogPath);
            Assert.Equal(Path.Combine(dir, "XhaiScreenCapture-data", "history"), portable.HistoryDirectory);
            Assert.Equal(Path.Combine(dir, "XhaiScreenCapture-data", "pins"), portable.PinsDirectory);
            Assert.Equal(Path.Combine(dir, "XhaiScreenCapture-data", "actions"), portable.ActionsDirectory);

            File.Delete(Path.Combine(dir, "portable.txt"));
            AppStoragePaths installedAgain = PortableStorage.Resolve(dir, AppData, LocalAppData, TempDir);
            Assert.False(installedAgain.IsPortable);
            Assert.Equal(Path.Combine(AppData, "XhaiScreenCapture", "settings.json"), installedAgain.SettingsPath);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void ActionPaths_PortableDirectory_BuildsTempImagePathUnderDataDirectory()
    {
        string actionsDir = @"C:\Portable\Xhai\XhaiScreenCapture-data\actions";
        DateTime time = new(2026, 12, 30, 9, 8, 7, 123);
        string path = ActionPaths.BuildTempImagePathInDirectory(actionsDir, time, 5);
        Assert.Equal(@"C:\Portable\Xhai\XhaiScreenCapture-data\actions\action_20261230_090807_123_5.png", path);
        Assert.StartsWith(actionsDir, path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ActionPaths_InstalledTempRoot_KeepsExistingLayout()
    {
        DateTime time = new(2026, 12, 30, 9, 8, 7, 123);
        string viaRoot = ActionPaths.BuildTempImagePath(@"C:\Temp", time, 2);
        string viaDir = ActionPaths.BuildTempImagePathInDirectory(
            ActionPaths.GetTempActionsDirectory(@"C:\Temp"), time, 2);
        Assert.Equal(@"C:\Temp\XhaiScreenCapture\actions\action_20261230_090807_123_2.png", viaRoot);
        Assert.Equal(viaRoot, viaDir);
    }

    [Fact]
    public void Resolve_BlankArguments_Throw()
    {
        Assert.ThrowsAny<ArgumentException>(() => PortableStorage.Resolve(" ", AppData, LocalAppData, TempDir));
        Assert.ThrowsAny<ArgumentException>(() => PortableStorage.Resolve(ExeDir, "", LocalAppData, TempDir));
        Assert.ThrowsAny<ArgumentException>(() => PortableStorage.Resolve(ExeDir, AppData, " ", TempDir));
        Assert.ThrowsAny<ArgumentException>(() => PortableStorage.Resolve(ExeDir, AppData, LocalAppData, ""));
    }
}

[Collection("WpfSta")]
public class V20AppThemeTests
{
    private readonly WpfStaFixture _wpf;

    public V20AppThemeTests(WpfStaFixture wpf)
    {
        _wpf = wpf;
    }

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    [Fact]
    public void ApplyTheme_LightRestoresStyleAColors()
    {
        _wpf.Run(() =>
        {
            try
            {
                AppTheme.ApplyTheme(false);
                Assert.False(AppTheme.IsDark);
                Assert.Equal(Rgb(0xF7, 0xFA, 0xFF), AppTheme.WindowBackgroundBrush.Color);
                Assert.Equal(Rgb(0xEA, 0xF1, 0xFC), AppTheme.WindowGradientBrush.GradientStops[1].Color);
                Assert.Equal(Rgb(0xFF, 0xFF, 0xFF), AppTheme.SurfaceBrush.Color);
                Assert.Equal(Rgb(0xF8, 0xFB, 0xFF), AppTheme.SurfaceMutedBrush.Color);
                Assert.Equal(Rgb(0xE2, 0xEA, 0xF6), AppTheme.BorderBrush.Color);
                Assert.Equal(Rgb(0xE4, 0xEC, 0xF7), AppTheme.CardBorderBrush.Color);
                Assert.Equal(Rgb(0x0F, 0x17, 0x2A), AppTheme.TextBrush.Color);
                Assert.Equal(Rgb(0x33, 0x41, 0x55), AppTheme.TextSecondaryBrush.Color);
                Assert.Equal(Rgb(0x64, 0x74, 0x8B), AppTheme.MutedBrush.Color);
                Assert.Equal(Rgb(0x25, 0x63, 0xEB), AppTheme.AccentBrush.Color);
                Assert.Equal(Rgb(0xE8, 0xF1, 0xFF), AppTheme.AccentSoftBrush.Color);
                Assert.Equal(Rgb(0xDC, 0x26, 0x26), AppTheme.DangerBrush.Color);
                Assert.Equal(Rgb(0xFE, 0xF2, 0xF2), AppTheme.DangerSoftBrush.Color);
                Assert.Equal(0x00F5E5D9, AppTheme.DwmBorderColorRef);
            }
            finally
            {
                AppTheme.ApplyTheme(false);
            }
        });
    }

    [Fact]
    public void ApplyTheme_DarkUpdatesExistingBrushInstancesAndRaisesThemeChanged()
    {
        _wpf.Run(() =>
        {
            int events = 0;
            void OnChanged() => events++;
            AppTheme.ThemeChanged += OnChanged;
            try
            {
                AppTheme.ApplyTheme(false);
                Color lightText = AppTheme.TextBrush.Color;
                Color lightSurface = AppTheme.SurfaceBrush.Color;
                Color lightWindow = AppTheme.WindowBackgroundBrush.Color;
                Color lightBorder = AppTheme.BorderBrush.Color;
                Color lightSecondaryHover = AppTheme.SecondaryHoverBrush.Color;
                Color lightTile = AppTheme.TileBackgroundBrush.Color;

                // 已存在控件共享同一可变画刷对象，主题切换后无需重建控件。
                var existingBorder = new Border { Background = AppTheme.SurfaceBrush, BorderBrush = AppTheme.BorderBrush };
                Color storedSurfaceBrushColor = ((SolidColorBrush)existingBorder.Background).Color;

                int before = events;
                AppTheme.ApplyTheme(true);
                Assert.True(AppTheme.IsDark);
                Assert.True(events > before);
                Assert.NotEqual(lightText, AppTheme.TextBrush.Color);
                Assert.NotEqual(lightSurface, AppTheme.SurfaceBrush.Color);
                Assert.NotEqual(lightWindow, AppTheme.WindowBackgroundBrush.Color);
                Assert.NotEqual(lightBorder, AppTheme.BorderBrush.Color);
                Assert.NotEqual(lightSecondaryHover, AppTheme.SecondaryHoverBrush.Color);
                Assert.NotEqual(lightTile, AppTheme.TileBackgroundBrush.Color);

                // 深色下文字/表面/边框对比与可读性：浅字深底、强调色为亮蓝。
                Assert.True(AppTheme.TextBrush.Color.R > 0xE0 && AppTheme.TextBrush.Color.G > 0xE0 && AppTheme.TextBrush.Color.B > 0xE0);
                Assert.True(AppTheme.SurfaceBrush.Color.R < 0x30 && AppTheme.SurfaceBrush.Color.G < 0x30 && AppTheme.SurfaceBrush.Color.B < 0x40);
                Assert.True(AppTheme.WindowBackgroundBrush.Color.R < 0x20);
                Assert.True(AppTheme.TextSecondaryBrush.Color.R > 0xA0);
                Assert.True(AppTheme.AccentBrush.Color.B > 0xC0);
                Assert.True(AppTheme.WindowGradientBrush.GradientStops[0].Color.R < 0x20);
                Assert.True(AppTheme.NavActiveGradientBrush.GradientStops[0].Color.R < 0x40);
                Assert.True(AppTheme.FontPreviewGradientBrush.GradientStops[0].Color.R < 0x40);
                Assert.NotEqual(Rgb(0x25, 0x63, 0xEB), AppTheme.AccentBrush.Color);
                Assert.NotEqual(0x00F5E5D9, AppTheme.DwmBorderColorRef);
                Assert.Equal(AppTheme.SurfaceBrush.Color, ((SolidColorBrush)existingBorder.Background).Color);
                Assert.NotEqual(storedSurfaceBrushColor, ((SolidColorBrush)existingBorder.Background).Color);
                Assert.Same(AppTheme.SurfaceBrush, existingBorder.Background);
            }
            finally
            {
                AppTheme.ThemeChanged -= OnChanged;
                AppTheme.ApplyTheme(false);
            }

            Assert.False(AppTheme.IsDark);
            Assert.Equal(Rgb(0x0F, 0x17, 0x2A), AppTheme.TextBrush.Color);
            Assert.Equal(Rgb(0xF7, 0xFA, 0xFF), AppTheme.WindowBackgroundBrush.Color);
            Assert.Equal(0x00F5E5D9, AppTheme.DwmBorderColorRef);
        });
    }

    [Fact]
    public void ApplyTheme_RepeatedSameValue_DoesNotRaiseEvent()
    {
        _wpf.Run(() =>
        {
            int events = 0;
            void OnChanged() => events++;
            try
            {
                AppTheme.ApplyTheme(false);
                AppTheme.ApplyTheme(false);
                AppTheme.ThemeChanged += OnChanged;
                AppTheme.ApplyTheme(false);
                Assert.Equal(0, events);
                AppTheme.ApplyTheme(true);
                Assert.Equal(1, events);
                AppTheme.ApplyTheme(true);
                Assert.Equal(1, events);
            }
            finally
            {
                AppTheme.ThemeChanged -= OnChanged;
                AppTheme.ApplyTheme(false);
            }
        });
    }

    [Fact]
    public void ApplyTheme_AfterApplyingTemplates_UpdatesWithoutFrozenBrushErrors()
    {
        _wpf.Run(() =>
        {
            try
            {
                AppTheme.ApplyTheme(false);
                var grid = new Grid();
                grid.Resources["dummy"] = 1;
                AppTheme.ApplyThemedScrollBars(grid);
                var controls = new FrameworkElement[]
                {
                    AppTheme.CreateButton("次要", AppButtonKind.Secondary),
                    AppTheme.CreateButton("主要", AppButtonKind.Primary),
                    AppTheme.CreateButton("危险", AppButtonKind.Danger),
                    AppTheme.CreateButton("幽灵", AppButtonKind.Ghost),
                    AppTheme.CreateNavigationButton("导航", "M0 0 L10 10", "导航"),
                };
                foreach (FrameworkElement control in controls)
                {
                    grid.Children.Add(control);
                }

                var checkBox = new CheckBox { Content = "复选" };
                AppTheme.StyleCheckBox(checkBox);
                grid.Children.Add(checkBox);
                var toggle = new CheckBox { Content = "开关" };
                AppTheme.StyleToggleSwitch(toggle);
                grid.Children.Add(toggle);
                var textBox = new TextBox();
                AppTheme.StyleTextBox(textBox);
                grid.Children.Add(textBox);
                grid.Children.Add(new ScrollBar());

                grid.Measure(new Size(800, 600));
                grid.Arrange(new Rect(0, 0, 800, 600));
                foreach (FrameworkElement element in controls)
                {
                    element.ApplyTemplate();
                }
                checkBox.ApplyTemplate();
                toggle.ApplyTemplate();
                textBox.ApplyTemplate();

                // 模板封存后，动态画刷不得被冻结（否则运行期切主题失败）；滚动条通过资源克隆刷新。
                Assert.False(AppTheme.AccentBrush.IsFrozen);
                Assert.False(AppTheme.AccentHoverBrush.IsFrozen);
                Assert.False(AppTheme.FocusRingBrush.IsFrozen);
                Assert.False(AppTheme.SecondaryHoverBrush.IsFrozen);
                Assert.False(AppTheme.ToggleTrackBrush.IsFrozen);
                Assert.False(AppTheme.TextBoxDisabledBrush.IsFrozen);
                Assert.False(AppTheme.NavHoverBrush.IsFrozen);
                Assert.False(AppTheme.NavActiveGradientBrush.IsFrozen);
                Assert.False(AppTheme.SurfaceBrush.IsFrozen);
                Assert.False(AppTheme.BorderStrongBrush.IsFrozen);
                Assert.False(AppTheme.ScrollBarThumbBrush.IsFrozen);
                Assert.False(AppTheme.CloseButtonHoverBrush.IsFrozen);

                AppTheme.ApplyTheme(true);
                Assert.True(AppTheme.IsDark);
                Assert.True(AppTheme.AccentBrush.Color.B > 0xC0);
                Assert.True(AppTheme.SurfaceBrush.Color.R < 0x30);
                var thumbBrush = (SolidColorBrush)grid.Resources["ThemeScrollBarThumb"];
                Assert.True(thumbBrush.Color.R > 0x30 && thumbBrush.Color.R < 0x80);
            }
            finally
            {
                AppTheme.ApplyTheme(false);
            }
        });
    }

    [Fact]
    public void CreateStyleABackdrop_RegistersScrollBarStyle_AndSurvivesThemeSwitch()
    {
        _wpf.Run(() =>
        {
            try
            {
                AppTheme.ApplyTheme(false);
                var content = new TextBlock { Text = "主题背景" };
                Grid backdrop = AppTheme.CreateStyleABackdrop(content);
                Assert.True(backdrop.Resources.Contains(typeof(ScrollBar)));
                Assert.Same(AppTheme.WindowGradientBrush, backdrop.Background);
                Assert.Contains(content, backdrop.Children.Cast<UIElement>());
                AppTheme.ApplyTheme(true);
                Assert.True(AppTheme.IsDark);
                Assert.Same(AppTheme.WindowGradientBrush, backdrop.Background);
            }
            finally
            {
                AppTheme.ApplyTheme(false);
            }
        });
    }
}
