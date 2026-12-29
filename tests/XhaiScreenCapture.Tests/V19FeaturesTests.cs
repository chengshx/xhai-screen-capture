using System.IO;
using System.Text;
using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

public class V19SettingsTests
{
    [Fact]
    public void Defaults_ForV19Fields_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;
        Assert.False(d.CustomCommandEnabled);
        Assert.Equal(string.Empty, d.CustomCommand);
        Assert.Equal(CustomCommandTrigger.AfterSave, d.CustomCommandTrigger);
        Assert.False(d.ImageHostEnabled);
        Assert.Equal(string.Empty, d.ImageHostUrl);
        Assert.Equal(string.Empty, d.ImageHostHeaders);
        Assert.Equal("file", d.ImageHostField);
        Assert.Equal(string.Empty, d.ImageHostLinkPath);
        Assert.Equal(ImageHostTrigger.Never, d.ImageHostTrigger);
    }

    [Fact]
    public void Parse_V018LegacyFile_WithoutV19Fields_UsesDefaultsWithoutWarnings()
    {
        const string legacy = """
        {
          "settingsVersion": 2,
          "hotkey": "Alt+A",
          "saveDirectory": null,
          "autostart": false,
          "magnifier": true,
          "snap": true,
          "snapThresholdPx": 8,
          "toolbarLabels": true,
          "uiFont": "等线",
          "fileNameTemplate": "{type}_{yyyyMMdd}_{HHmmss}",
          "captureDelaySeconds": 0,
          "fullscreenHotkey": "Ctrl+Alt+A",
          "fixedRegionHotkey": "Ctrl+Alt+F",
          "includeCursor": false,
          "hidePinsOnCapture": false,
          "historyEnabled": true,
          "copyOnSave": false,
          "autoSaveOnCopy": false,
          "mosaicStyle": "pixelate",
          "mosaicSize": "medium",
          "textSize": "medium",
          "textBackground": "none",
          "watermarkEnabled": false,
          "watermarkText": "便捷截屏小工具",
          "watermarkPosition": "bottom-right",
          "watermarkOpacity": "medium",
          "ocrLanguage": "auto",
          "restorePinsOnStartup": true,
          "saveFormat": "jpg",
          "imageQuality": "high",
          "captureSaveHotkey": "Ctrl+Alt+S",
          "capturePinHotkey": "Ctrl+Alt+Y",
          "captureOcrHotkey": "Ctrl+Alt+O",
          "fixedRegion": null
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.False(result.Settings.CustomCommandEnabled);
        Assert.Equal(string.Empty, result.Settings.CustomCommand);
        Assert.Equal(CustomCommandTrigger.AfterSave, result.Settings.CustomCommandTrigger);
        Assert.False(result.Settings.ImageHostEnabled);
        Assert.Equal("file", result.Settings.ImageHostField);
        Assert.Equal(ImageHostTrigger.Never, result.Settings.ImageHostTrigger);
    }

    [Fact]
    public void Parse_ValidV19Fields_Normalizes()
    {
        const string json = """
        {
          "customCommandEnabled": true,
          "customCommand": "  powershell -NoProfile -File D:\\scripts\\upload.ps1 \"{file}\"  ",
          "customCommandTrigger": "BOTH",
          "imageHostEnabled": true,
          "imageHostUrl": "  https://img.example.com/upload?token=abc  ",
          "imageHostHeaders": "Authorization: Bearer t\r\nX-Trace: 1",
          "imageHostField": "  image  ",
          "imageHostLinkPath": " $.data.url ",
          "imageHostTrigger": "COPY"
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(json);
        Assert.Empty(result.Warnings);
        Assert.True(result.Settings.CustomCommandEnabled);
        Assert.Equal("powershell -NoProfile -File D:\\scripts\\upload.ps1 \"{file}\"", result.Settings.CustomCommand);
        Assert.Equal(CustomCommandTrigger.AfterSaveAndCopy, result.Settings.CustomCommandTrigger);
        Assert.True(result.Settings.ImageHostEnabled);
        Assert.Equal("https://img.example.com/upload?token=abc", result.Settings.ImageHostUrl);
        Assert.Equal("Authorization: Bearer t\nX-Trace: 1", result.Settings.ImageHostHeaders);
        Assert.Equal("image", result.Settings.ImageHostField);
        Assert.Equal("$.data.url", result.Settings.ImageHostLinkPath);
        Assert.Equal(ImageHostTrigger.AfterCopy, result.Settings.ImageHostTrigger);
    }

    [Theory]
    [InlineData("save", CustomCommandTrigger.AfterSave)]
    [InlineData("COPY", CustomCommandTrigger.AfterCopy)]
    [InlineData("Both", CustomCommandTrigger.AfterSaveAndCopy)]
    public void Parse_CustomCommandTrigger_Valid(string raw, CustomCommandTrigger expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "customCommandTrigger": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.CustomCommandTrigger);
    }

    [Theory]
    [InlineData("\"never\"")]
    [InlineData("\"after-save\"")]
    [InlineData("\"\"")]
    [InlineData("1")]
    [InlineData("null")]
    public void Parse_CustomCommandTrigger_Invalid_FallsBackToSaveWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "customCommandTrigger": {{jsonValue}} }""");
        Assert.Equal(CustomCommandTrigger.AfterSave, result.Settings.CustomCommandTrigger);
        Assert.Contains(result.Warnings, warning => warning.Contains("customCommandTrigger", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("never", ImageHostTrigger.Never)]
    [InlineData("SAVE", ImageHostTrigger.AfterSave)]
    [InlineData("Copy", ImageHostTrigger.AfterCopy)]
    [InlineData("both", ImageHostTrigger.AfterSaveAndCopy)]
    public void Parse_ImageHostTrigger_Valid(string raw, ImageHostTrigger expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "imageHostTrigger": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.ImageHostTrigger);
    }

    [Theory]
    [InlineData("\"always\"")]
    [InlineData("\"\"")]
    [InlineData("2")]
    [InlineData("null")]
    public void Parse_ImageHostTrigger_Invalid_FallsBackToNeverWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "imageHostTrigger": {{jsonValue}} }""");
        Assert.Equal(ImageHostTrigger.Never, result.Settings.ImageHostTrigger);
        Assert.Contains(result.Warnings, warning => warning.Contains("imageHostTrigger", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"echo hi\\nnext\"")]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_CustomCommand_InvalidOrControl_FallsBackToEmptyWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "customCommand": {{jsonValue}} }""");
        Assert.Equal(string.Empty, result.Settings.CustomCommand);
        Assert.Contains(result.Warnings, warning => warning.Contains("customCommand", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_CustomCommandEnabledTrue_WithEmptyOrInvalidCommand_DisablesWithWarning()
    {
        SettingsParseResult missing = SettingsCodec.Parse("""{ "customCommandEnabled": true }""");
        Assert.False(missing.Settings.CustomCommandEnabled);
        Assert.Contains(missing.Warnings, warning => warning.Contains("customCommandEnabled", StringComparison.Ordinal));

        SettingsParseResult invalid = SettingsCodec.Parse("""{ "customCommandEnabled": true, "customCommand": "bad\ncommand" }""");
        Assert.False(invalid.Settings.CustomCommandEnabled);
        Assert.Equal(string.Empty, invalid.Settings.CustomCommand);
        Assert.Contains(invalid.Warnings, warning => warning.Contains("customCommandEnabled", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("ftp://example.com/upload")]
    [InlineData("example.com/upload")]
    [InlineData("http://exa mple.com/u")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://")]
    public void Parse_ImageHostUrl_Invalid_FallsBackToEmptyWithWarning(string url)
    {
        string json = "{\"imageHostUrl\": \"" + url + "\"}";
        SettingsParseResult result = SettingsCodec.Parse(json);
        Assert.Equal(string.Empty, result.Settings.ImageHostUrl);
        Assert.Contains(result.Warnings, warning => warning.Contains("imageHostUrl", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_ImageHostEnabledTrue_WithEmptyOrInvalidUrl_DisablesWithWarning()
    {
        SettingsParseResult missing = SettingsCodec.Parse("""{ "imageHostEnabled": true }""");
        Assert.False(missing.Settings.ImageHostEnabled);
        Assert.Contains(missing.Warnings, warning => warning.Contains("imageHostEnabled", StringComparison.Ordinal));

        SettingsParseResult invalid = SettingsCodec.Parse("""{ "imageHostEnabled": true, "imageHostUrl": "ftp://x/upload" }""");
        Assert.False(invalid.Settings.ImageHostEnabled);
        Assert.Equal(string.Empty, invalid.Settings.ImageHostUrl);
        Assert.Contains(invalid.Warnings, warning => warning.Contains("imageHostEnabled", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_InvalidHeadersFieldLinkPath_FallBackWithWarnings()
    {
        SettingsParseResult badHeaders = SettingsCodec.Parse("""{ "imageHostHeaders": "NoColonLine" }""");
        Assert.Equal(string.Empty, badHeaders.Settings.ImageHostHeaders);
        Assert.Contains(badHeaders.Warnings, warning => warning.Contains("imageHostHeaders", StringComparison.Ordinal));

        SettingsParseResult badField = SettingsCodec.Parse("""{ "imageHostField": "bad\\\"field" }""");
        Assert.Equal("file", badField.Settings.ImageHostField);
        Assert.Contains(badField.Warnings, warning => warning.Contains("imageHostField", StringComparison.Ordinal));

        SettingsParseResult emptyField = SettingsCodec.Parse("""{ "imageHostField": "   " }""");
        Assert.Empty(emptyField.Warnings);
        Assert.Equal("file", emptyField.Settings.ImageHostField);

        SettingsParseResult badPath = SettingsCodec.Parse("""{ "imageHostLinkPath": "data..url" }""");
        Assert.Equal(string.Empty, badPath.Settings.ImageHostLinkPath);
        Assert.Contains(badPath.Warnings, warning => warning.Contains("imageHostLinkPath", StringComparison.Ordinal));

        SettingsParseResult nonString = SettingsCodec.Parse("""{ "imageHostHeaders": 42, "imageHostLinkPath": 42, "imageHostField": 42, "imageHostUrl": 42, "customCommand": 42 }""");
        Assert.Equal(string.Empty, nonString.Settings.ImageHostHeaders);
        Assert.Equal(string.Empty, nonString.Settings.ImageHostLinkPath);
        Assert.Equal("file", nonString.Settings.ImageHostField);
        Assert.Equal(string.Empty, nonString.Settings.ImageHostUrl);
        Assert.Equal(string.Empty, nonString.Settings.CustomCommand);
        Assert.Equal(5, nonString.Warnings.Count(warning => warning.Contains("字段类型无效", StringComparison.Ordinal)));
    }

    [Fact]
    public void Serialize_AndParse_V19Fields_RoundTrip()
    {
        var settings = new AppSettings
        {
            CustomCommandEnabled = true,
            CustomCommand = "python action.py \"{file}\" {w} {h}",
            CustomCommandTrigger = CustomCommandTrigger.AfterCopy,
            ImageHostEnabled = true,
            ImageHostUrl = "https://img.example.com/api/upload",
            ImageHostHeaders = "Authorization: Bearer secret-token\nX-Trace: 1",
            ImageHostField = "image",
            ImageHostLinkPath = "data.url",
            ImageHostTrigger = ImageHostTrigger.AfterSave,
        };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"customCommandEnabled\": true", json);
        Assert.Contains("\"customCommandTrigger\": \"copy\"", json);
        Assert.Contains("\"imageHostEnabled\": true", json);
        Assert.Contains("\"imageHostField\": \"image\"", json);
        Assert.Contains("\"imageHostLinkPath\": \"data.url\"", json);
        Assert.Contains("\"imageHostTrigger\": \"save\"", json);
        Assert.Contains("Authorization: Bearer secret-token\\nX-Trace: 1", json);

        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(settings.CustomCommandEnabled, parsed.Settings.CustomCommandEnabled);
        Assert.Equal(settings.CustomCommand, parsed.Settings.CustomCommand);
        Assert.Equal(settings.CustomCommandTrigger, parsed.Settings.CustomCommandTrigger);
        Assert.Equal(settings.ImageHostEnabled, parsed.Settings.ImageHostEnabled);
        Assert.Equal(settings.ImageHostUrl, parsed.Settings.ImageHostUrl);
        Assert.Equal(settings.ImageHostHeaders, parsed.Settings.ImageHostHeaders);
        Assert.Equal(settings.ImageHostField, parsed.Settings.ImageHostField);
        Assert.Equal(settings.ImageHostLinkPath, parsed.Settings.ImageHostLinkPath);
        Assert.Equal(settings.ImageHostTrigger, parsed.Settings.ImageHostTrigger);
    }

    [Fact]
    public void Serialize_InvalidModel_NormalizesToDefaults()
    {
        string json = SettingsCodec.Serialize(new AppSettings
        {
            CustomCommandEnabled = true,
            CustomCommand = "   ",
            CustomCommandTrigger = (CustomCommandTrigger)99,
            ImageHostEnabled = true,
            ImageHostUrl = "ftp://invalid",
            ImageHostHeaders = "NoColon",
            ImageHostField = "bad\"field",
            ImageHostLinkPath = "data..url",
            ImageHostTrigger = (ImageHostTrigger)99,
        });
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.False(parsed.Settings.CustomCommandEnabled);
        Assert.Equal(string.Empty, parsed.Settings.CustomCommand);
        Assert.Equal(CustomCommandTrigger.AfterSave, parsed.Settings.CustomCommandTrigger);
        Assert.False(parsed.Settings.ImageHostEnabled);
        Assert.Equal(string.Empty, parsed.Settings.ImageHostUrl);
        Assert.Equal(string.Empty, parsed.Settings.ImageHostHeaders);
        Assert.Equal("file", parsed.Settings.ImageHostField);
        Assert.Equal(string.Empty, parsed.Settings.ImageHostLinkPath);
        Assert.Equal(ImageHostTrigger.Never, parsed.Settings.ImageHostTrigger);
    }
}

public class V19ActionTriggerTests
{
    [Fact]
    public void DefaultsAndConstants()
    {
        Assert.Equal(30, ActionTimeouts.DefaultTimeoutSeconds);
        Assert.Equal(CustomCommandTrigger.AfterSave, default(CustomCommandTrigger));
        Assert.Equal(ImageHostTrigger.Never, default(ImageHostTrigger));
    }

    [Theory]
    [InlineData(CustomCommandTrigger.AfterSave, "save", "保存后")]
    [InlineData(CustomCommandTrigger.AfterCopy, "copy", "复制后")]
    [InlineData(CustomCommandTrigger.AfterSaveAndCopy, "both", "保存与复制后")]
    public void CustomTrigger_ValuesAndNames(CustomCommandTrigger trigger, string value, string display)
    {
        Assert.Equal(value, ActionTriggers.ToSettingsValue(trigger));
        Assert.Equal(display, ActionTriggers.GetDisplayName(trigger));
        Assert.True(ActionTriggers.TryParseCustomTrigger(value, out CustomCommandTrigger parsed));
        Assert.Equal(trigger, parsed);
        Assert.True(ActionTriggers.TryParseCustomTrigger(value.ToUpperInvariant(), out CustomCommandTrigger parsedUpper));
        Assert.Equal(trigger, parsedUpper);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("never")]
    [InlineData("after-save")]
    [InlineData("save-copy")]
    public void TryParseCustomTrigger_Invalid(string? raw)
    {
        Assert.False(ActionTriggers.TryParseCustomTrigger(raw, out CustomCommandTrigger parsed));
        Assert.Equal(CustomCommandTrigger.AfterSave, parsed);
    }

    [Theory]
    [InlineData(ImageHostTrigger.Never, "never", "不自动")]
    [InlineData(ImageHostTrigger.AfterSave, "save", "保存后")]
    [InlineData(ImageHostTrigger.AfterCopy, "copy", "复制后")]
    [InlineData(ImageHostTrigger.AfterSaveAndCopy, "both", "保存与复制后")]
    public void ImageHostTrigger_ValuesAndNames(ImageHostTrigger trigger, string value, string display)
    {
        Assert.Equal(value, ActionTriggers.ToSettingsValue(trigger));
        Assert.Equal(display, ActionTriggers.GetDisplayName(trigger));
        Assert.True(ActionTriggers.TryParseImageHostTrigger(value, out ImageHostTrigger parsed));
        Assert.Equal(trigger, parsed);
        Assert.True(ActionTriggers.TryParseImageHostTrigger(" " + value.ToUpperInvariant() + " ", out ImageHostTrigger parsedUpper));
        Assert.Equal(trigger, parsedUpper);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("always")]
    [InlineData("manual")]
    public void TryParseImageHostTrigger_Invalid(string? raw)
    {
        Assert.False(ActionTriggers.TryParseImageHostTrigger(raw, out ImageHostTrigger parsed));
        Assert.Equal(ImageHostTrigger.Never, parsed);
    }

    [Theory]
    [InlineData(CustomCommandTrigger.AfterSave, true, false)]
    [InlineData(CustomCommandTrigger.AfterCopy, false, true)]
    [InlineData(CustomCommandTrigger.AfterSaveAndCopy, true, true)]
    public void ShouldRunOnCustom_TriggerPolicy(CustomCommandTrigger trigger, bool onSave, bool onCopy)
    {
        Assert.Equal(onSave, ActionTriggers.ShouldRunOnCustom(trigger, ActionEventKind.Save));
        Assert.Equal(onCopy, ActionTriggers.ShouldRunOnCustom(trigger, ActionEventKind.Copy));
    }

    [Theory]
    [InlineData(ImageHostTrigger.Never, false, false)]
    [InlineData(ImageHostTrigger.AfterSave, true, false)]
    [InlineData(ImageHostTrigger.AfterCopy, false, true)]
    [InlineData(ImageHostTrigger.AfterSaveAndCopy, true, true)]
    public void ShouldRunOnImageHost_TriggerPolicy(ImageHostTrigger trigger, bool onSave, bool onCopy)
    {
        Assert.Equal(onSave, ActionTriggers.ShouldRunOnImageHost(trigger, ActionEventKind.Save));
        Assert.Equal(onCopy, ActionTriggers.ShouldRunOnImageHost(trigger, ActionEventKind.Copy));
    }
}

public class V19CustomCommandTests
{
    [Fact]
    public void Template_Expand_ReplacesAllPlaceholders()
    {
        string expanded = CustomCommandTemplate.Expand(
            "tool --file \"{file}\" --type {type} --size {w}x{h} --unknown {other}",
            @"C:\Temp\my shot.png",
            CaptureFileType.LongScreenshot,
            1080,
            4096);
        Assert.Equal("tool --file \"C:\\Temp\\my shot.png\" --type 长截图 --size 1080x4096 --unknown {other}", expanded);

        Assert.Equal("贴图 800x600", CustomCommandTemplate.Expand("{type} {w}x{h}", null, CaptureFileType.Pin, 800, 600));
        Assert.Equal("截图 ", CustomCommandTemplate.Expand("{type} {w}", "x", CaptureFileType.Screenshot, 0, 10));
        Assert.Equal("prefix{x}", CustomCommandTemplate.Expand("prefix{x}", "f", CaptureFileType.Screenshot, 1, 1));
        Assert.Equal(string.Empty, CustomCommandTemplate.Expand("", "f", CaptureFileType.Screenshot, 1, 1));
        Assert.Equal("a{b", CustomCommandTemplate.Expand("a{b", "f", CaptureFileType.Screenshot, 1, 1));
    }

    [Fact]
    public void Template_DoesNotRescanInsertedFilePath()
    {
        string expanded = CustomCommandTemplate.Expand("run {file} {type}", @"C:\tmp\{type}\{w}.png", CaptureFileType.Screenshot, 10, 20);
        Assert.Equal(@"run C:\tmp\{type}\{w}.png 截图", expanded);
    }

    [Fact]
    public void Text_NormalizeAndSummarize()
    {
        Assert.Equal("hello", CustomCommandText.NormalizeClipboardText("  hello \r\n"));
        Assert.Equal(string.Empty, CustomCommandText.NormalizeClipboardText(" \r\n\t "));
        Assert.Equal(string.Empty, CustomCommandText.NormalizeClipboardText(null));
        Assert.Equal("line1 line2 line3", CustomCommandText.Summarize("  line1\n\r\nline2\t  line3  "));
        Assert.Equal("hello world", CustomCommandText.Summarize("hello   world"));
        Assert.Equal(string.Empty, CustomCommandText.Summarize("   "));

        string longText = new('a', 100);
        string summary = CustomCommandText.Summarize(longText, 80);
        Assert.Equal(80, summary.Length);
        Assert.EndsWith("…", summary);
        Assert.Equal(new string('a', 79) + "…", summary);

        Assert.Equal("abc", CustomCommandText.Summarize("abc", 3));
        Assert.Equal("ab…", CustomCommandText.Summarize("abcd", 3));
    }

    [Fact]
    public void Text_SuccessAndFailureMessages()
    {
        Assert.Equal("自定义动作已执行", CustomCommandText.BuildSuccessMessage(""));
        Assert.Equal("自定义动作已执行", CustomCommandText.BuildSuccessMessage("  \n "));
        Assert.Equal("自定义动作已执行：https://img.example/u/1", CustomCommandText.BuildSuccessMessage("  https://img.example/u/1\n"));
        Assert.Equal("自定义动作已执行：a b", CustomCommandText.BuildSuccessMessage("a\r\nb"));

        var timeout = new CustomCommandRunResult(false, true, -1, string.Empty, string.Empty, 30000);
        Assert.Contains("超时（30 秒）", CustomCommandText.BuildFailureMessage(timeout));
        var exit = new CustomCommandRunResult(false, false, 7, string.Empty, string.Empty, 12);
        Assert.Contains("退出码 7", CustomCommandText.BuildFailureMessage(exit));
        var start = new CustomCommandRunResult(false, false, -1, string.Empty, string.Empty, 1, "Win32Exception");
        Assert.Contains("无法启动命令", CustomCommandText.BuildFailureMessage(start));
    }

    [Fact]
    public void TempPath_AndSequence()
    {
        string root = Path.Combine(Path.GetTempPath(), "orca-v19-test-root");
        string path = ActionPaths.BuildTempImagePath(root, new DateTime(2026, 12, 29, 1, 2, 3, 456), 4);
        Assert.Equal(Path.Combine(root, "XhaiScreenCapture", "actions", "action_20261229_010203_456_4.png"), path);
        Assert.Equal(Path.Combine(root, "XhaiScreenCapture", "actions"), ActionPaths.GetTempActionsDirectory(root));
        Assert.True(ActionPaths.NextSequence() >= 1);
    }

    [Fact]
    public void LogFields_RedactCommandUrlAndHeaders()
    {
        string command = "powershell -File C:\\secret\\upload.ps1 -Token SUPER_SECRET_TOKEN";
        string commandSummary = ActionLogFields.CommandSummary(command);
        Assert.Equal($"command_chars={command.Length}", commandSummary);
        Assert.DoesNotContain("powershell", commandSummary, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SUPER_SECRET_TOKEN", commandSummary);

        string url = "https://secret-host.example/upload?token=URL_SECRET_123&sig=xyz";
        string urlSummary = ActionLogFields.UrlSummary(url);
        Assert.Contains($"url_chars={url.Length}", urlSummary);
        Assert.DoesNotContain("secret-host", urlSummary, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("URL_SECRET_123", urlSummary);
        Assert.Equal("url_configured=False url_chars=0", ActionLogFields.UrlSummary(""));
        Assert.Equal("url_configured=False url_chars=0", ActionLogFields.UrlSummary(null));

        string headers = "Authorization: Bearer HEADER_SECRET_456\nX-Custom: value";
        string headersSummary = ActionLogFields.HeadersSummary(headers);
        Assert.Contains("headers_configured=True", headersSummary);
        Assert.Contains("header_lines=2", headersSummary);
        Assert.Contains($"headers_chars={headers.Length}", headersSummary);
        Assert.DoesNotContain("Authorization", headersSummary, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("HEADER_SECRET_456", headersSummary);
        Assert.DoesNotContain("X-Custom", headersSummary, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("headers_configured=False header_lines=0 headers_chars=0", ActionLogFields.HeadersSummary(" "));
    }

    [Fact]
    public async Task Runner_Command_StdoutAndExitCodeAndTimeout()
    {
        CustomCommandRunResult ok = await CustomCommandRunner.RunAsync("echo hello-v19", TimeSpan.FromSeconds(10));
        Assert.True(ok.Success);
        Assert.False(ok.TimedOut);
        Assert.Equal(0, ok.ExitCode);
        Assert.Equal("hello-v19", CustomCommandText.NormalizeClipboardText(ok.Stdout));

        CustomCommandRunResult failed = await CustomCommandRunner.RunAsync("echo oops & exit /b 7", TimeSpan.FromSeconds(10));
        Assert.False(failed.Success);
        Assert.False(failed.TimedOut);
        Assert.Equal(7, failed.ExitCode);
        Assert.Equal("oops", CustomCommandText.NormalizeClipboardText(failed.Stdout));

        CustomCommandRunResult empty = await CustomCommandRunner.RunAsync("exit /b 0", TimeSpan.FromSeconds(10));
        Assert.True(empty.Success);
        Assert.Equal(string.Empty, CustomCommandText.NormalizeClipboardText(empty.Stdout));

        CustomCommandRunResult timedOut = await CustomCommandRunner.RunAsync("ping -n 10 127.0.0.1 >nul", TimeSpan.FromMilliseconds(300));
        Assert.False(timedOut.Success);
        Assert.True(timedOut.TimedOut);
        Assert.True(timedOut.ElapsedMs < 8000);
    }

    [Fact]
    public async Task Runner_EmptyCommand_FailsWithoutStart()
    {
        CustomCommandRunResult result = await CustomCommandRunner.RunAsync("   ", TimeSpan.FromSeconds(1));
        Assert.False(result.Success);
        Assert.Equal("empty-command", result.StartError);
    }
}

public class V19ImageHostTests
{
    private static readonly DateTime Sample = new(2026, 12, 29, 1, 2, 3);

    [Fact]
    public void Rules_NormalizeCommand()
    {
        Assert.True(CustomCommandRules.TryNormalizeCommand("  echo hi  ", out string normalized, out string? error));
        Assert.Null(error);
        Assert.Equal("echo hi", normalized);
        Assert.True(CustomCommandRules.TryNormalizeCommand("", out normalized, out error));
        Assert.Equal(string.Empty, normalized);
        Assert.True(CustomCommandRules.TryNormalizeCommand(null, out normalized, out error));
        Assert.Equal(string.Empty, normalized);

        Assert.False(CustomCommandRules.TryNormalizeCommand("echo\nhi", out _, out error));
        Assert.Contains("控制字符", error, StringComparison.Ordinal);
        Assert.False(CustomCommandRules.TryNormalizeCommand(new string('a', CustomCommandRules.MaxCommandLength + 1), out _, out error));
        Assert.Contains("过长", error, StringComparison.Ordinal);
        Assert.True(CustomCommandRules.TryNormalizeCommand(new string('a', CustomCommandRules.MaxCommandLength), out normalized, out error));
        Assert.Equal(CustomCommandRules.MaxCommandLength, normalized.Length);
    }

    [Theory]
    [InlineData("http://127.0.0.1:8080/upload")]
    [InlineData("https://img.example.com/api/upload?token=abc&sig=1")]
    [InlineData("  HTTPS://IMG.EXAMPLE.COM/upload  ")]
    public void Rules_Url_Valid(string raw)
    {
        Assert.True(ImageHostRules.TryNormalizeUrl(raw, out string normalized, out string? error));
        Assert.Null(error);
        Assert.Equal(raw.Trim(), normalized);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    [InlineData("ftp://example.com/u", "")]
    [InlineData("file:///C:/upload", "")]
    [InlineData("example.com/upload", "")]
    [InlineData("http://exa mple.com/u", "")]
    [InlineData("http://example.com/u\nx", "")]
    [InlineData("http:///nohost", "")]
    [InlineData("javascript:alert(1)", "")]
    public void Rules_Url_InvalidOrEmpty(string? raw, string expected)
    {
        bool ok = ImageHostRules.TryNormalizeUrl(raw, out string normalized, out string? error);
        if (string.IsNullOrWhiteSpace(raw))
        {
            Assert.True(ok);
            Assert.Equal(string.Empty, normalized);
        }
        else
        {
            Assert.False(ok);
            Assert.Equal(expected, normalized);
            Assert.False(string.IsNullOrEmpty(error));
        }
    }

    [Fact]
    public void Rules_Url_TooLongRejected()
    {
        string longUrl = "http://example.com/" + new string('a', ImageHostRules.MaxUrlLength);
        Assert.False(ImageHostRules.TryNormalizeUrl(longUrl, out _, out string? error));
        Assert.Contains("过长", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Rules_Headers_NormalizeAndRejectInvalid()
    {
        Assert.True(ImageHostRules.TryNormalizeHeaders("  Authorization : Bearer abc  \r\n\r\n X-Trace: 1 \nX-Url: https://x/y ", out string normalized, out string? error));
        Assert.Null(error);
        Assert.Equal("Authorization: Bearer abc\nX-Trace: 1\nX-Url: https://x/y", normalized);

        Assert.True(ImageHostRules.TryNormalizeHeaders("", out normalized, out error));
        Assert.Equal(string.Empty, normalized);
        Assert.True(ImageHostRules.TryNormalizeHeaders(null, out normalized, out error));
        Assert.Equal(string.Empty, normalized);

        Assert.False(ImageHostRules.TryNormalizeHeaders("NoColon", out _, out error));
        Assert.Contains("格式无效", error, StringComparison.Ordinal);
        Assert.False(ImageHostRules.TryNormalizeHeaders(": value", out _, out error));
        Assert.False(ImageHostRules.TryNormalizeHeaders("Bad Name: value", out _, out error));
        Assert.False(ImageHostRules.TryNormalizeHeaders("Bad(Name): value", out _, out error));
        Assert.True(ImageHostRules.TryNormalizeHeaders("X-Url: https://x/y", out _, out error));
        Assert.False(ImageHostRules.TryNormalizeHeaders("X-A: a\tb", out _, out error));
        Assert.Contains("控制字符", error, StringComparison.Ordinal);
        Assert.False(ImageHostRules.TryNormalizeHeaders(new string('a', ImageHostRules.MaxHeadersLength + 1), out _, out error));
        Assert.Contains("过长", error, StringComparison.Ordinal);
        Assert.True(ImageHostRules.TryNormalizeHeaders("X-Empty:", out normalized, out error));
        Assert.Equal("X-Empty:", normalized);
    }

    [Fact]
    public void Headers_TryParse_ReturnsOrderedNameValues()
    {
        Assert.True(ImageHostHeaders.TryParse("Authorization: Bearer abc\nX-Custom-Header: value:with:colon\nX-Empty:", out IReadOnlyList<ImageHostHeader> headers, out string? error));
        Assert.Null(error);
        Assert.Equal(3, headers.Count);
        Assert.Equal(new ImageHostHeader("Authorization", "Bearer abc"), headers[0]);
        Assert.Equal(new ImageHostHeader("X-Custom-Header", "value:with:colon"), headers[1]);
        Assert.Equal(new ImageHostHeader("X-Empty", ""), headers[2]);

        Assert.True(ImageHostHeaders.TryParse("", out headers, out error));
        Assert.Null(error);
        Assert.Empty(headers);

        Assert.False(ImageHostHeaders.TryParse("Broken", out headers, out error));
        Assert.Empty(headers);
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Rules_FieldName_NormalizeAndRejectInvalid()
    {
        Assert.True(ImageHostRules.TryNormalizeFieldName("  image  ", out string normalized, out string? error));
        Assert.Null(error);
        Assert.Equal("image", normalized);
        Assert.True(ImageHostRules.TryNormalizeFieldName(null, out normalized, out error));
        Assert.Equal("file", normalized);
        Assert.True(ImageHostRules.TryNormalizeFieldName("   ", out normalized, out error));
        Assert.Equal("file", normalized);
        Assert.False(ImageHostRules.TryNormalizeFieldName("a\"b", out _, out error));
        Assert.False(ImageHostRules.TryNormalizeFieldName("a\\b", out _, out error));
        Assert.False(ImageHostRules.TryNormalizeFieldName("a\nb", out _, out error));
        Assert.False(ImageHostRules.TryNormalizeFieldName(new string('a', ImageHostRules.MaxFieldNameLength + 1), out _, out error));
    }

    [Theory]
    [InlineData("data.url", true, "data.url")]
    [InlineData(" $.data.url ", true, "$.data.url")]
    [InlineData("data.items[0].url", true, "data.items[0].url")]
    [InlineData("[0].url", true, "[0].url")]
    [InlineData("", true, "")]
    [InlineData("   ", true, "")]
    [InlineData("data..url", false, "")]
    [InlineData("data[abc].url", false, "")]
    [InlineData("data[0.url", false, "")]
    [InlineData("data url", false, "")]
    public void Rules_LinkPath(string raw, bool expectValid, string expectedNormalized)
    {
        bool ok = ImageHostRules.TryNormalizeLinkPath(raw, out string normalized, out string? error);
        Assert.Equal(expectValid, ok);
        if (expectValid)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.False(string.IsNullOrEmpty(error));
        }

        Assert.Equal(expectedNormalized, normalized);
    }

    [Fact]
    public void Rules_LinkPath_TooLongRejected()
    {
        string longPath = "data." + new string('a', ImageHostRules.MaxLinkPathLength);
        Assert.False(ImageHostRules.TryNormalizeLinkPath(longPath, out _, out string? error));
        Assert.Contains("过长", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Request_BuildMultipart_ContentAndEscaping()
    {
        byte[] fileBytes = { 0x89, 0x50, 0x4E, 0x47, 0x01, 0x02 };
        ImageHostMultipart multipart = ImageHostRequest.BuildMultipart("image", "shot_1.png", fileBytes, "BOUNDARY123");
        Assert.Equal("multipart/form-data; boundary=BOUNDARY123", multipart.ContentType);
        string prefix = "--BOUNDARY123\r\nContent-Disposition: form-data; name=\"image\"; filename=\"shot_1.png\"\r\nContent-Type: image/png\r\n\r\n";
        string suffix = "\r\n--BOUNDARY123--\r\n";
        byte[] prefixBytes = Encoding.UTF8.GetBytes(prefix);
        byte[] suffixBytes = Encoding.UTF8.GetBytes(suffix);
        Assert.Equal(prefixBytes.Length + fileBytes.Length + suffixBytes.Length, multipart.Body.Length);
        Assert.Equal(prefixBytes, multipart.Body.Take(prefixBytes.Length).ToArray());
        Assert.Equal(fileBytes, multipart.Body.Skip(prefixBytes.Length).Take(fileBytes.Length).ToArray());
        Assert.Equal(suffixBytes, multipart.Body.Skip(prefixBytes.Length + fileBytes.Length).ToArray());

        ImageHostMultipart escaped = ImageHostRequest.BuildMultipart("a\"b\\c", "x\"y\\z\r\n.png", fileBytes, "B2");
        string headerText = Encoding.UTF8.GetString(escaped.Body);
        Assert.Contains("name=\"a\\\"b\\\\c\"; filename=\"x\\\"y\\\\z.png\"", headerText, StringComparison.Ordinal);
        Assert.Contains("Content-Type: image/png", headerText, StringComparison.Ordinal);

        ImageHostMultipart defaults = ImageHostRequest.BuildMultipart("  ", " ", fileBytes, "B3");
        string defaultHeader = Encoding.UTF8.GetString(defaults.Body);
        Assert.Contains("name=\"file\"; filename=\"image.png\"", defaultHeader, StringComparison.Ordinal);

        Assert.StartsWith("----XhaiBoundary", ImageHostRequest.CreateBoundary(), StringComparison.Ordinal);
        Assert.NotEqual(ImageHostRequest.CreateBoundary(), ImageHostRequest.CreateBoundary());
        Assert.Throws<ArgumentException>(() => ImageHostRequest.BuildMultipart("file", "a.png", fileBytes, " "));
        Assert.Throws<ArgumentNullException>(() => ImageHostRequest.BuildMultipart("file", "a.png", null!, "B"));
    }

    [Fact]
    public void Request_BuildUploadFileName_UsesTemplateAndPng()
    {
        Assert.Equal("截图_20261229_010203.png", ImageHostRequest.BuildUploadFileName(Sample, CaptureFileType.Screenshot, null, 100, 200));
        Assert.Equal("长截图_20261229_010203.png", ImageHostRequest.BuildUploadFileName(Sample, CaptureFileType.LongScreenshot, CaptureNaming.DefaultFileNameTemplate, 100, 200));
        Assert.Equal("up_贴图_800x600_4.png", ImageHostRequest.BuildUploadFileName(Sample, CaptureFileType.Pin, "up_{type}_{w}x{h}_{seq}", 800, 600, 4));
        Assert.Equal("截图_20261229_010203.png", ImageHostRequest.BuildUploadFileName(Sample, CaptureFileType.Screenshot, "{bad}", 100, 200));
        Assert.EndsWith(".png", ImageHostRequest.BuildUploadFileName(Sample, CaptureFileType.Screenshot, "{type}.jpg", 100, 200));
    }

    [Fact]
    public void Response_ExtractLink_JsonPathAndFallbacks()
    {
        ImageHostLinkResult ok = ImageHostResponse.ExtractLink("""{"code":0,"data":{"url":" https://img.example.com/a.png "}}""", "data.url");
        Assert.True(ok.Success);
        Assert.True(ok.ExtractedFromPath);
        Assert.Equal("https://img.example.com/a.png", ok.Link);
        Assert.Null(ok.Error);

        ImageHostLinkResult nested = ImageHostResponse.ExtractLink("""{"data":{"items":[{"link":"https://x/1"},{"link":"https://x/2"}]}}""", "data.items[1].link");
        Assert.True(nested.Success);
        Assert.True(nested.ExtractedFromPath);
        Assert.Equal("https://x/2", nested.Link);

        ImageHostLinkResult dollar = ImageHostResponse.ExtractLink("""{"data":{"url":"https://x/dollar"}}""", "$.data.url");
        Assert.True(dollar.Success);
        Assert.True(dollar.ExtractedFromPath);
        Assert.Equal("https://x/dollar", dollar.Link);

        ImageHostLinkResult rootArray = ImageHostResponse.ExtractLink("""[{"url":"https://x/arr0"}]""", "[0].url");
        Assert.True(rootArray.Success);
        Assert.True(rootArray.ExtractedFromPath);
        Assert.Equal("https://x/arr0", rootArray.Link);
    }

    [Fact]
    public void Response_ExtractLink_BlankPath_UsesWholeBody()
    {
        string body = """  {"data":{"url":"https://x/ignored"}}  """;
        ImageHostLinkResult result = ImageHostResponse.ExtractLink(body, "");
        Assert.True(result.Success);
        Assert.False(result.ExtractedFromPath);
        Assert.Equal(body.Trim(), result.Link);
        Assert.Equal(body.Trim(), ImageHostResponse.ExtractLink(body, null).Link);
    }

    [Fact]
    public void Response_ExtractLink_NonJsonOrMissingOrEmptyField_FallsBackToWholeBody()
    {
        string plain = "  https://plain.example.test/p/xyz \n";
        ImageHostLinkResult nonJson = ImageHostResponse.ExtractLink(plain, "data.url");
        Assert.True(nonJson.Success);
        Assert.False(nonJson.ExtractedFromPath);
        Assert.Equal("https://plain.example.test/p/xyz", nonJson.Link);

        string missingJson = """{"data":{"other":"x"}}""";
        ImageHostLinkResult missing = ImageHostResponse.ExtractLink(missingJson, "data.url");
        Assert.True(missing.Success);
        Assert.False(missing.ExtractedFromPath);
        Assert.Equal(missingJson, missing.Link);

        string emptyField = """{"data":{"url":"   "}}""";
        ImageHostLinkResult empty = ImageHostResponse.ExtractLink(emptyField, "data.url");
        Assert.True(empty.Success);
        Assert.False(empty.ExtractedFromPath);
        Assert.Equal(emptyField, empty.Link);

        ImageHostLinkResult numberField = ImageHostResponse.ExtractLink("""{"data":{"url":123}}""", "data.url");
        Assert.True(numberField.Success);
        Assert.False(numberField.ExtractedFromPath);
        Assert.Equal("""{"data":{"url":123}}""", numberField.Link);

        string tooDeep = """{"data":{"items":[]}}""";
        ImageHostLinkResult outOfRange = ImageHostResponse.ExtractLink(tooDeep, "data.items[5].url");
        Assert.True(outOfRange.Success);
        Assert.False(outOfRange.ExtractedFromPath);
        Assert.Equal(tooDeep, outOfRange.Link);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n ")]
    public void Response_ExtractLink_EmptyBody_Fails(string? body)
    {
        ImageHostLinkResult result = ImageHostResponse.ExtractLink(body, "data.url");
        Assert.False(result.Success);
        Assert.Equal(string.Empty, result.Link);
        Assert.False(string.IsNullOrEmpty(result.Error));
    }
}
