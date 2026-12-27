using System.IO;
using XhaiScreenCapture.Core.Autostart;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

public class SettingsCodecTests
{
    [Fact]
    public void Defaults_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;

        Assert.Equal("Alt+A", d.Hotkey);
        Assert.Null(d.SaveDirectory);
        Assert.False(d.Autostart);
        Assert.True(d.Magnifier);
        Assert.True(d.Snap);
        Assert.Equal(8, d.SnapThresholdPx);
        Assert.Equal(1, AppSettings.MinSnapThresholdPx);
        Assert.Equal(32, AppSettings.MaxSnapThresholdPx);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyInput_ReturnsDefaultsWithoutWarnings(string? json)
    {
        SettingsParseResult result = SettingsCodec.Parse(json);

        Assert.Equal(AppSettings.Default, result.Settings);
        Assert.Empty(result.Warnings);
        Assert.Null(result.WarningText);
    }

    [Fact]
    public void Parse_V01FileWithOnlyHotkey_IsCompatible()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "hotkey": "Ctrl+Shift+F9" }""");

        Assert.Empty(result.Warnings);
        Assert.Equal("Ctrl+Shift+F9", result.Settings.Hotkey);
        Assert.Null(result.Settings.SaveDirectory);
        Assert.False(result.Settings.Autostart);
        Assert.True(result.Settings.Magnifier);
        Assert.True(result.Settings.Snap);
        Assert.Equal(8, result.Settings.SnapThresholdPx);
    }

    [Fact]
    public void Parse_EmptyObject_ReturnsDefaultsWithoutWarnings()
    {
        SettingsParseResult result = SettingsCodec.Parse("{}");

        Assert.Equal(AppSettings.Default, result.Settings);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void SerializeAndParse_FullSettings_RoundTripsAndNormalizes()
    {
        var settings = new AppSettings
        {
            Hotkey = "ctrl+alt+f10",
            SaveDirectory = "  D:\\截图 保存\\Shots  ",
            Autostart = true,
            Magnifier = false,
            Snap = false,
            SnapThresholdPx = 12,
        };

        string json = SettingsCodec.Serialize(settings);

        Assert.Contains("\"hotkey\": \"Ctrl+Alt+F10\"", json);
        Assert.Contains("\"saveDirectory\": \"D:\\\\截图 保存\\\\Shots\"", json);
        Assert.Contains("\"autostart\": true", json);
        Assert.Contains("\"magnifier\": false", json);
        Assert.Contains("\"snap\": false", json);
        Assert.Contains("\"snapThresholdPx\": 12", json);

        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(
            new AppSettings
            {
                Hotkey = "Ctrl+Alt+F10",
                SaveDirectory = "D:\\截图 保存\\Shots",
                Autostart = true,
                Magnifier = false,
                Snap = false,
                SnapThresholdPx = 12,
            },
            parsed.Settings);
    }

    [Fact]
    public void Serialize_Default_WritesEveryFieldWithDefaults()
    {
        string json = SettingsCodec.Serialize(AppSettings.Default);

        Assert.Contains("\"hotkey\": \"Alt+A\"", json);
        Assert.Contains("\"saveDirectory\": null", json);
        Assert.Contains("\"autostart\": false", json);
        Assert.Contains("\"magnifier\": true", json);
        Assert.Contains("\"snap\": true", json);
        Assert.Contains("\"snapThresholdPx\": 8", json);
        Assert.Equal(AppSettings.Default, SettingsCodec.Parse(json).Settings);
    }

    [Fact]
    public void Parse_FieldsAreCaseInsensitive_UnknownFieldsIgnored()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "Hotkey": "alt+a", "MAGNIFIER": false, "SnapThresholdPx": 14, "unknown": { "x": 1 } }""");

        Assert.Empty(result.Warnings);
        Assert.Equal("Alt+A", result.Settings.Hotkey);
        Assert.False(result.Settings.Magnifier);
        Assert.Equal(14, result.Settings.SnapThresholdPx);
        Assert.True(result.Settings.Snap);
    }

    [Theory]
    [InlineData("{not valid json")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("\"just a string\"")]
    [InlineData("{ \"hotkey\": ")]
    public void Parse_CorruptOrNonObjectJson_FallsBackToDefaultsWithWarning(string json)
    {
        SettingsParseResult result = SettingsCodec.Parse(json);

        Assert.Equal(AppSettings.Default, result.Settings);
        Assert.NotEmpty(result.Warnings);
        Assert.NotNull(result.WarningText);
        Assert.True(result.WarningText!.Contains("settings.json") || result.WarningText.Contains("hotkey"), result.WarningText);
    }

    [Fact]
    public void Parse_InvalidFields_FallBackIndividuallyAndKeepValidOnes()
    {
        const string json = """{ "hotkey": "Ctrl+", "magnifier": false, "snap": "yes", "autostart": 1, "snapThresholdPx": 100, "saveDirectory": 123 }""";

        SettingsParseResult result = SettingsCodec.Parse(json);

        Assert.Equal("Alt+A", result.Settings.Hotkey);       // 无效热键 → 默认
        Assert.False(result.Settings.Magnifier);             // 有效字段保留
        Assert.True(result.Settings.Snap);                   // 类型错误 → 默认 true
        Assert.False(result.Settings.Autostart);             // 类型错误 → 默认 false
        Assert.Equal(8, result.Settings.SnapThresholdPx);    // 超范围 → 默认 8
        Assert.Null(result.Settings.SaveDirectory);          // 类型错误 → 默认 null
        Assert.Equal(5, result.Warnings.Count);

        string warning = result.WarningText!;
        Assert.Contains("hotkey", warning);
        Assert.Contains("snap", warning);
        Assert.Contains("autostart", warning);
        Assert.Contains("snapThresholdPx", warning);
        Assert.Contains("saveDirectory", warning);
    }

    [Theory]
    [InlineData("""{ "hotkey": 123 }""", "hotkey")]
    [InlineData("""{ "hotkey": null }""", "hotkey")]
    [InlineData("""{ "hotkey": "A" }""", "hotkey")]
    [InlineData("""{ "hotkey": "Alt+Ctrl" }""", "hotkey")]
    public void Parse_InvalidHotkey_FallsBackToDefaultHotkey(string json, string expectedToken)
    {
        SettingsParseResult result = SettingsCodec.Parse(json);

        Assert.Equal("Alt+A", result.Settings.Hotkey);
        Assert.NotEmpty(result.Warnings);
        Assert.Contains(expectedToken, result.WarningText);
    }

    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(32, 32, false)]
    [InlineData(0, 8, true)]
    [InlineData(33, 8, true)]
    [InlineData(-5, 8, true)]
    public void Parse_SnapThreshold_ValidatesRange(int raw, int expected, bool expectWarning)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "snapThresholdPx": {{raw}} }""");

        Assert.Equal(expected, result.Settings.SnapThresholdPx);
        Assert.Equal(expectWarning, result.Warnings.Count > 0);
        if (expectWarning)
        {
            Assert.Contains("snapThresholdPx", result.WarningText);
        }
    }

    [Theory]
    [InlineData("""{ "snapThresholdPx": "8" }""")]
    [InlineData("""{ "snapThresholdPx": true }""")]
    [InlineData("""{ "snapThresholdPx": null }""")]
    [InlineData("""{ "snapThresholdPx": 8.5 }""")]
    public void Parse_SnapThresholdWrongType_FallsBackToDefault(string json)
    {
        SettingsParseResult result = SettingsCodec.Parse(json);

        Assert.Equal(8, result.Settings.SnapThresholdPx);
        Assert.Contains("snapThresholdPx", result.WarningText);
    }

    [Theory]
    [InlineData("""{ "saveDirectory": null }""", null, false)]
    [InlineData("""{ "saveDirectory": "" }""", null, false)]
    [InlineData("""{ "saveDirectory": "   " }""", null, false)]
    [InlineData("""{ "saveDirectory": "  C:\\Shots  " }""", "C:\\Shots", false)]
    [InlineData("""{ "saveDirectory": 42 }""", null, true)]
    [InlineData("""{ "saveDirectory": false }""", null, true)]
    public void Parse_SaveDirectory_NormalizesNullOrTrimmed(string json, string? expected, bool expectWarning)
    {
        SettingsParseResult result = SettingsCodec.Parse(json);

        Assert.Equal(expected, result.Settings.SaveDirectory);
        Assert.Equal(expectWarning, result.Warnings.Count > 0);
    }

    [Fact]
    public void Serialize_NormalizesInvalidModelValues()
    {
        var invalid = new AppSettings
        {
            Hotkey = "definitely not a hotkey",
            SaveDirectory = "   ",
            SnapThresholdPx = 999,
        };

        string json = SettingsCodec.Serialize(invalid);

        Assert.Contains("\"hotkey\": \"Alt+A\"", json);
        Assert.Contains("\"saveDirectory\": null", json);
        Assert.Contains("\"snapThresholdPx\": 32", json);
    }
}

public class SettingsStoreTests
{
    [Fact]
    public void Load_MissingFile_ReturnsDefaultsAndMetadata()
    {
        string directory = Path.Combine(Path.GetTempPath(), "xhai-settings-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new SettingsStore(Path.Combine(directory, "nested", "settings.json"));

            SettingsLoadResult result = store.Load();

            Assert.False(result.FileExisted);
            Assert.True(result.UsedDefaults);
            Assert.Empty(result.Warnings);
            Assert.Equal(AppSettings.Default, result.Settings);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveThenLoad_RoundTripsAndCreatesDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "xhai-settings-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            string path = Path.Combine(directory, "nested", "settings.json");
            var store = new SettingsStore(path);
            var settings = new AppSettings
            {
                Hotkey = "Ctrl+Shift+F8",
                SaveDirectory = Path.Combine(directory, "我的截图"),
                Autostart = true,
                Magnifier = false,
                Snap = true,
                SnapThresholdPx = 10,
            };

            store.Save(settings);

            Assert.True(File.Exists(path));
            Assert.False(File.Exists(path + ".tmp"));

            SettingsLoadResult loaded = store.Load();
            Assert.True(loaded.FileExisted);
            Assert.False(loaded.UsedDefaults);
            Assert.Empty(loaded.Warnings);
            Assert.Equal(settings, loaded.Settings);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Load_CorruptFile_FallsBackToDefaultsWithWarning()
    {
        string directory = Path.Combine(Path.GetTempPath(), "xhai-settings-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "settings.json");
            File.WriteAllText(path, "{ broken json !!!");
            var store = new SettingsStore(path);

            SettingsLoadResult result = store.Load();

            Assert.True(result.FileExisted);
            Assert.True(result.UsedDefaults);
            Assert.NotEmpty(result.Warnings);
            Assert.Equal(AppSettings.Default, result.Settings);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Load_V01File_PreservesHotkey()
    {
        string directory = Path.Combine(Path.GetTempPath(), "xhai-settings-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "settings.json");
            File.WriteAllText(path, """{"hotkey":"Ctrl+Shift+F9"}""");
            var store = new SettingsStore(path);

            SettingsLoadResult result = store.Load();

            Assert.True(result.FileExisted);
            Assert.False(result.UsedDefaults);
            Assert.Equal("Ctrl+Shift+F9", result.Settings.Hotkey);
            Assert.True(result.Settings.Magnifier);
            Assert.True(result.Settings.Snap);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }
}

public class SaveDirectoryTests
{
    [Fact]
    public void ResolveSaveDirectory_PrefersCustomNonEmptyElseDefault()
    {
        string defaultDir = CaptureNaming.GetDefaultDirectory();

        Assert.Equal(defaultDir, CaptureNaming.ResolveSaveDirectory(null));
        Assert.Equal(defaultDir, CaptureNaming.ResolveSaveDirectory(""));
        Assert.Equal(defaultDir, CaptureNaming.ResolveSaveDirectory("   "));
        Assert.Equal(@"D:\My Shots", CaptureNaming.ResolveSaveDirectory("  D:\\My Shots  "));
        Assert.Equal(@"C:\截图", CaptureNaming.ResolveSaveDirectory(@"C:\截图"));
    }
}

public class AutostartCommandTests
{
    [Fact]
    public void Constants_MatchSpecification()
    {
        Assert.Equal("XhaiScreenCapture", AutostartCommand.RunValueName);
        Assert.Equal("--autostart", AutostartCommand.AutostartArgument);
    }

    [Fact]
    public void Build_WithSystemRuntime_WritesDirectQuotedExeWithFlag()
    {
        string command = AutostartCommand.Build(@"C:\Apps\xhai\xhai.exe", userDotnetRoot: null);

        Assert.Equal("\"C:\\Apps\\xhai\\xhai.exe\" --autostart", command);
    }

    [Fact]
    public void Build_Direct_WithoutFlag_OmitsAutostartArgument()
    {
        Assert.Equal("\"C:\\Apps\\xhai\\xhai.exe\"", AutostartCommand.Build(@"C:\Apps\xhai\xhai.exe", null, includeAutostartArgument: false));
    }

    [Fact]
    public void Build_WithUserLocalRuntime_WrapsInCmdSettingDotnetRoot()
    {
        string command = AutostartCommand.Build(@"C:\Apps\xhai\xhai.exe", @"C:\Users\Me\.dotnet");

        Assert.Equal(
            "cmd.exe /d /s /c \"set \"DOTNET_ROOT=C:\\Users\\Me\\.dotnet\" && start \"\" \"C:\\Apps\\xhai\\xhai.exe\" --autostart\"",
            command);
    }

    [Fact]
    public void Build_PathsWithSpaces_AreQuoted()
    {
        string command = AutostartCommand.Build(@"C:\Program Files\xhai tools\Xhai Screen Capture.exe", @"C:\Users\Me User\.dotnet");

        Assert.Equal(
            "cmd.exe /d /s /c \"set \"DOTNET_ROOT=C:\\Users\\Me User\\.dotnet\" && start \"\" \"C:\\Program Files\\xhai tools\\Xhai Screen Capture.exe\" --autostart\"",
            command);
        Assert.Contains("\"C:\\Program Files\\xhai tools\\Xhai Screen Capture.exe\" --autostart", AutostartCommand.Build(@"C:\Program Files\xhai tools\Xhai Screen Capture.exe", null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Build_BlankDotnetRoot_TreatedAsNoWrapper(string? root)
    {
        Assert.Equal("\"C:\\xhai.exe\" --autostart", AutostartCommand.Build(@"C:\xhai.exe", root));
    }

    [Fact]
    public void Build_TrailingBackslashOnRoot_IsPreservedInsideQuotes()
    {
        string command = AutostartCommand.Build(@"C:\xhai.exe", @"C:\Users\Me\.dotnet\");

        Assert.Equal("cmd.exe /d /s /c \"set \"DOTNET_ROOT=C:\\Users\\Me\\.dotnet\\\" && start \"\" \"C:\\xhai.exe\" --autostart\"", command);
    }

    [Fact]
    public void Build_RejectsInvalidPaths()
    {
        Assert.Throws<ArgumentException>(() => AutostartCommand.Build("", @"C:\Users\Me\.dotnet"));
        Assert.Throws<ArgumentException>(() => AutostartCommand.Build("   ", null));
        Assert.Throws<ArgumentException>(() => AutostartCommand.Build("C:\\bad\"exe.exe", null));
        Assert.Throws<ArgumentException>(() => AutostartCommand.Build("C:\\xhai.exe", "C:\\bad\"root"));
        Assert.Throws<ArgumentException>(() => AutostartCommand.Build("C:\\xhai.exe", "C:\\bad\nroot"));
    }

    [Theory]
    [InlineData(new[] { "--autostart" }, true)]
    [InlineData(new[] { "--AUTOSTART" }, true)]
    [InlineData(new[] { "--hotkey", "Alt+A", "--autostart" }, true)]
    [InlineData(new[] { "--hotkey", "Alt+A" }, false)]
    [InlineData(new string[0], false)]
    public void HasAutostartArgument_DetectsFlagIgnoringCase(string[] args, bool expected)
    {
        Assert.Equal(expected, AutostartCommand.HasAutostartArgument(args));
    }
}

public class HotkeyVirtualKeyTests
{
    [Theory]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x78, "Ctrl+Shift+F9")]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x50, "Ctrl+Alt+P")]
    [InlineData(HotkeyModifiers.None, 0x7B, "F12")]
    [InlineData(HotkeyModifiers.None, 0x2C, "PrintScreen")]
    [InlineData(HotkeyModifiers.Alt, 0x70, "Alt+F1")]
    [InlineData(HotkeyModifiers.Alt | HotkeyModifiers.Windows, 0x26, "Alt+Win+Up")]
    [InlineData(HotkeyModifiers.Shift, 0x31, "Shift+1")]
    [InlineData(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift | HotkeyModifiers.Windows, 0x5A, "Ctrl+Alt+Shift+Win+Z")]
    public void TryFromVirtualKey_ValidCombinations_ProduceCanonicalGesture(HotkeyModifiers modifiers, int vk, string expected)
    {
        bool ok = HotkeyGesture.TryFromVirtualKey(modifiers, vk, out HotkeyGesture gesture, out string error);

        Assert.True(ok, error);
        Assert.Equal(string.Empty, error);
        Assert.Equal(expected, gesture.ToDisplayString());
        Assert.True(HotkeyGesture.TryParse(expected, out HotkeyGesture parsed, out _));
        Assert.Equal(parsed, gesture);
    }

    [Theory]
    [InlineData(HotkeyModifiers.None, 0x41)]      // 普通字母无修饰键
    [InlineData(HotkeyModifiers.None, 0x31)]      // 普通数字无修饰键
    [InlineData(HotkeyModifiers.Alt, 0x0D)]       // Enter 不在支持列表
    [InlineData(HotkeyModifiers.Alt, 0x1B)]       // Esc 不在支持列表
    [InlineData(HotkeyModifiers.Alt, 0x60)]       // 小键盘 0 不在支持列表
    [InlineData(HotkeyModifiers.Alt, 0x5B)]       // 左 Win 键不能作主键
    [InlineData((HotkeyModifiers)0x100, 0x41)]    // 未知修饰位
    public void TryFromVirtualKey_InvalidCombinations_ReturnFalseWithError(HotkeyModifiers modifiers, int vk)
    {
        bool ok = HotkeyGesture.TryFromVirtualKey(modifiers, vk, out _, out string error);

        Assert.False(ok);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void TryFromVirtualKey_SupportsNamedNavigationKeys()
    {
        Assert.True(HotkeyGesture.TryFromVirtualKey(HotkeyModifiers.Alt, 0x21, out HotkeyGesture pgup, out _));
        Assert.Equal("Alt+PageUp", pgup.ToDisplayString());
        Assert.True(HotkeyGesture.TryFromVirtualKey(HotkeyModifiers.Control, 0x2E, out HotkeyGesture del, out _));
        Assert.Equal("Ctrl+Delete", del.ToDisplayString());
        Assert.True(HotkeyGesture.TryFromVirtualKey(HotkeyModifiers.Control, 0x20, out HotkeyGesture space, out _));
        Assert.Equal("Ctrl+Space", space.ToDisplayString());
    }
}
