using System.IO;
using System.Text;
using System.Windows;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.App.Update;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Storage;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.Core.Upgrade;

namespace XhaiScreenCapture.Tests;

public class V23UpdateSettingsTests
{
    [Fact]
    public void Defaults_MatchSpecification()
    {
        AppSettings settings = AppSettings.Default;
        Assert.True(settings.AutoUpdateCheck);
        Assert.True(AppSettings.DefaultAutoUpdateCheck);
        Assert.Equal(string.Empty, settings.UpdateFeedUrl);
        Assert.Equal(string.Empty, settings.UpdateSkippedVersion);
        Assert.Equal(string.Empty, settings.LastUpdateCheck);
    }

    [Fact]
    public void Parse_LegacyV022WithoutUpdateFields_UsesDefaultsWithoutWarnings()
    {
        const string legacy = """
        {
          "settingsVersion": 2,
          "hotkey": "Alt+A",
          "uiLanguage": "zh-CN",
          "gifHotkey": "Ctrl+Alt+G",
          "gifFps": 10,
          "gifMaxSeconds": 30,
          "gifScale": 100
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.True(result.Settings.AutoUpdateCheck);
        Assert.Equal(string.Empty, result.Settings.UpdateFeedUrl);
        Assert.Equal(string.Empty, result.Settings.UpdateSkippedVersion);
        Assert.Equal(string.Empty, result.Settings.LastUpdateCheck);
    }

    [Fact]
    public void Parse_ValidUpdateFields_Normalizes()
    {
        const string json = """
        {
          "autoUpdateCheck": false,
          "updateFeedUrl": "  http://127.0.0.1:18765/latest.json  ",
          "updateSkippedVersion": "  0.23.1  ",
          "lastUpdateCheck": "2026-12-30T18:00:00+08:00"
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(json);
        Assert.Empty(result.Warnings);
        Assert.False(result.Settings.AutoUpdateCheck);
        Assert.Equal("http://127.0.0.1:18765/latest.json", result.Settings.UpdateFeedUrl);
        Assert.Equal("0.23.1", result.Settings.UpdateSkippedVersion);
        Assert.Equal("2026-12-30T10:00:00Z", result.Settings.LastUpdateCheck);

        SettingsParseResult https = SettingsCodec.Parse("""{ "updateFeedUrl": "https://updates.example.test/x/latest.json" }""");
        Assert.Empty(https.Warnings);
        Assert.Equal("https://updates.example.test/x/latest.json", https.Settings.UpdateFeedUrl);
    }

    [Fact]
    public void Parse_EmptyUpdateValues_ValidWithoutWarnings()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "autoUpdateCheck": true, "updateFeedUrl": "  ", "updateSkippedVersion": " ", "lastUpdateCheck": "" }""");
        Assert.Empty(result.Warnings);
        Assert.True(result.Settings.AutoUpdateCheck);
        Assert.Equal(string.Empty, result.Settings.UpdateFeedUrl);
        Assert.Equal(string.Empty, result.Settings.UpdateSkippedVersion);
        Assert.Equal(string.Empty, result.Settings.LastUpdateCheck);
    }

    [Theory]
    [InlineData("\"true\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("[]")]
    public void Parse_InvalidAutoUpdateCheck_FallsBackTrueWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "autoUpdateCheck": {{jsonValue}} }""");
        Assert.True(result.Settings.AutoUpdateCheck);
        Assert.Contains(result.Warnings, w => w.Contains("autoUpdateCheck", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"ftp://example.com/latest.json\"")]
    [InlineData("\"file:///C:/latest.json\"")]
    [InlineData("\"not-a-url\"")]
    [InlineData("\"//example.com/latest.json\"")]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_InvalidUpdateFeedUrl_FallsBackDefaultWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "updateFeedUrl": {{jsonValue}} }""");
        Assert.Equal(string.Empty, result.Settings.UpdateFeedUrl);
        Assert.Contains(result.Warnings, w => w.Contains("updateFeedUrl", StringComparison.Ordinal));
        Assert.Equal(UpdateFeedRules.DefaultFeedUrl, UpdateFeedRules.ResolveFeedUrl(result.Settings.UpdateFeedUrl));
    }

    [Fact]
    public void Parse_TooLongUpdateFeedUrl_FallsBackDefaultWithWarning()
    {
        string longUrl = "https://example.test/" + new string('a', UpdateFeedRules.MaxUrlLength);
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "updateFeedUrl": "{{longUrl}}" }""");
        Assert.Equal(string.Empty, result.Settings.UpdateFeedUrl);
        Assert.Contains(result.Warnings, w => w.Contains("updateFeedUrl", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"not-a-version\"")]
    [InlineData("\"1.2.3.4.5\"")]
    [InlineData("123")]
    [InlineData("null")]
    public void Parse_InvalidSkippedVersion_FallsBackEmptyWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "updateSkippedVersion": {{jsonValue}} }""");
        Assert.Equal(string.Empty, result.Settings.UpdateSkippedVersion);
        Assert.Contains(result.Warnings, w => w.Contains("updateSkippedVersion", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"not-a-date\"")]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_InvalidLastUpdateCheck_FallsBackEmptyWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "lastUpdateCheck": {{jsonValue}} }""");
        Assert.Equal(string.Empty, result.Settings.LastUpdateCheck);
        Assert.Contains(result.Warnings, w => w.Contains("lastUpdateCheck", StringComparison.Ordinal));
    }

    [Fact]
    public void Serialize_RoundTrip_PreservesUpdateFields()
    {
        var settings = AppSettings.Default with
        {
            AutoUpdateCheck = false,
            UpdateFeedUrl = "https://updates.example.test/latest.json",
            UpdateSkippedVersion = "0.24.0",
            LastUpdateCheck = "2026-12-30T10:00:00Z",
        };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"autoUpdateCheck\": false", json);
        Assert.Contains("\"updateFeedUrl\": \"https://updates.example.test/latest.json\"", json);
        Assert.Contains("\"updateSkippedVersion\": \"0.24.0\"", json);
        Assert.Contains("\"lastUpdateCheck\": \"2026-12-30T10:00:00Z\"", json);

        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.False(parsed.Settings.AutoUpdateCheck);
        Assert.Equal("https://updates.example.test/latest.json", parsed.Settings.UpdateFeedUrl);
        Assert.Equal("0.24.0", parsed.Settings.UpdateSkippedVersion);
        Assert.Equal("2026-12-30T10:00:00Z", parsed.Settings.LastUpdateCheck);
    }

    [Fact]
    public void Serialize_NormalizesInvalidUpdateFields()
    {
        var settings = AppSettings.Default with
        {
            UpdateFeedUrl = "ftp://bad/feed",
            UpdateSkippedVersion = "not-a-version",
            LastUpdateCheck = "bad-date",
        };
        string json = SettingsCodec.Serialize(settings);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(string.Empty, parsed.Settings.UpdateFeedUrl);
        Assert.Equal(string.Empty, parsed.Settings.UpdateSkippedVersion);
        Assert.Equal(string.Empty, parsed.Settings.LastUpdateCheck);
    }
}

public class V23UpdateFeedRulesTests
{
    [Fact]
    public void Defaults_MatchSpecification()
    {
        Assert.Equal("https://github.com/chengshx/xhai-screen-capture/releases/latest/download/latest.json", UpdateFeedRules.DefaultFeedUrl);
        Assert.Equal("https://github.com/chengshx/xhai-screen-capture/releases/latest", UpdateFeedRules.ReleasesPageUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ftp://example.com/feed")]
    [InlineData("not a url")]
    public void ResolveFeedUrl_EmptyOrInvalid_UsesDefault(string? stored)
    {
        Assert.Equal(UpdateFeedRules.DefaultFeedUrl, UpdateFeedRules.ResolveFeedUrl(stored));
    }

    [Theory]
    [InlineData("http://127.0.0.1:18765/latest.json")]
    [InlineData("https://updates.example.test/latest.json?channel=stable")]
    public void ResolveFeedUrl_Custom_ReturnsTrimmed(string url)
    {
        Assert.Equal(url, UpdateFeedRules.ResolveFeedUrl("  " + url + "  "));
    }

    [Theory]
    [InlineData(null, "", true)]
    [InlineData("  ", "", true)]
    [InlineData("http://127.0.0.1:18765/latest.json", "http://127.0.0.1:18765/latest.json", true)]
    [InlineData("https://example.test/latest.json", "https://example.test/latest.json", true)]
    [InlineData("ftp://example.test/latest.json", "", false)]
    [InlineData("file:///C:/latest.json", "", false)]
    [InlineData("javascript:alert(1)", "", false)]
    [InlineData("/relative/latest.json", "", false)]
    [InlineData("http:///nohost", "", false)]
    public void TryNormalizeFeedUrl_ValidatesHttpAbsolute(string? raw, string expected, bool ok)
    {
        bool result = UpdateFeedRules.TryNormalizeFeedUrl(raw, out string normalized, out string? error);
        Assert.Equal(ok, result);
        Assert.Equal(expected, normalized);
        if (ok)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.False(string.IsNullOrWhiteSpace(error));
        }
    }

    [Fact]
    public void TryNormalizeFeedUrl_RejectsControlCharsAndTooLong()
    {
        Assert.False(UpdateFeedRules.TryNormalizeFeedUrl("https://example.test/a\nb", out _, out _));
        Assert.False(UpdateFeedRules.TryNormalizeFeedUrl("https://example.test/" + new string('a', UpdateFeedRules.MaxUrlLength), out _, out _));
    }

    [Fact]
    public void IsDefaultFeedUrl_IgnoresCaseAndWhitespace()
    {
        Assert.True(UpdateFeedRules.IsDefaultFeedUrl(UpdateFeedRules.DefaultFeedUrl));
        Assert.True(UpdateFeedRules.IsDefaultFeedUrl("  " + UpdateFeedRules.DefaultFeedUrl.ToUpperInvariant() + " "));
        Assert.False(UpdateFeedRules.IsDefaultFeedUrl("https://example.test/latest.json"));
        Assert.False(UpdateFeedRules.IsDefaultFeedUrl(null));
    }
}

public class V23UpdateManifestTests
{
    private static string Sha(char c = 'a') => new(c, 64);

    [Fact]
    public void Parse_ValidFullManifest()
    {
        string json = $$"""
        {
          "version": "0.24.0",
          "url": "https://github.com/chengshx/xhai-screen-capture/releases/download/v0.24.0/XhaiScreenCapture-Setup-0.24.0.exe",
          "sha256": "{{Sha('A')}}",
          "size": 72213206,
          "notes": "修复若干问题\n新增功能",
          "minVersion": "0.20.0",
          "force": true,
          "publishedAt": "2026-12-30",
          "unknown": "ignored"
        }
        """;
        Assert.True(UpdateManifestParser.TryParse(json, out UpdateManifest? manifest, out string error), error);
        Assert.NotNull(manifest);
        Assert.Equal("0.24.0", manifest!.Version);
        Assert.Equal("https://github.com/chengshx/xhai-screen-capture/releases/download/v0.24.0/XhaiScreenCapture-Setup-0.24.0.exe", manifest.Url);
        Assert.Equal(new string('a', 64), manifest.Sha256);
        Assert.Equal(72213206L, manifest.Size);
        Assert.Equal("修复若干问题\n新增功能", manifest.Notes);
        Assert.Equal("0.20.0", manifest.MinVersion);
        Assert.True(manifest.Force);
        Assert.Equal("2026-12-30", manifest.PublishedAt);
    }

    [Fact]
    public void Parse_ValidMinimalRequiredOnly_DefaultsOptional()
    {
        string json = $$"""{ "version": "0.23.1", "url": "http://127.0.0.1:18765/setup.exe", "sha256": "{{Sha()}}" }""";
        Assert.True(UpdateManifestParser.TryParse(json, out UpdateManifest? manifest, out string error), error);
        Assert.NotNull(manifest);
        Assert.Equal("0.23.1", manifest!.Version);
        Assert.Null(manifest.Size);
        Assert.Equal(string.Empty, manifest.Notes);
        Assert.Null(manifest.MinVersion);
        Assert.False(manifest.Force);
        Assert.Null(manifest.PublishedAt);
    }

    [Fact]
    public void Parse_OptionalNulls_AreTreatedAsAbsent()
    {
        string json = $$"""{ "version": "0.23.1", "url": "https://example.test/a.exe", "sha256": "{{Sha()}}", "size": null, "notes": null, "minVersion": null, "force": null, "publishedAt": null }""";
        Assert.True(UpdateManifestParser.TryParse(json, out UpdateManifest? manifest, out string error), error);
        Assert.NotNull(manifest);
        Assert.Null(manifest!.Size);
        Assert.Equal(string.Empty, manifest.Notes);
        Assert.Null(manifest.MinVersion);
        Assert.False(manifest.Force);
        Assert.Null(manifest.PublishedAt);
    }

    [Fact]
    public void Parse_PropertyNamesAreCaseInsensitive()
    {
        string json = $$"""{ "Version": "0.23.1", "URL": "https://example.test/a.exe", "SHA256": "{{Sha()}}", "Force": true }""";
        Assert.True(UpdateManifestParser.TryParse(json, out UpdateManifest? manifest, out _));
        Assert.NotNull(manifest);
        Assert.True(manifest!.Force);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{not-json")]
    [InlineData("[]")]
    [InlineData("\"just-a-string\"")]
    public void Parse_BadJsonOrNonObject_Fails(string? json)
    {
        Assert.False(UpdateManifestParser.TryParse(json, out UpdateManifest? manifest, out string error));
        Assert.Null(manifest);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{ "version": "", "url": "https://example.test/a.exe", "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" }""")]
    [InlineData("""{ "version": "not-a-version", "url": "https://example.test/a.exe", "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" }""")]
    [InlineData("""{ "version": 123, "url": "https://example.test/a.exe", "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" }""")]
    [InlineData("""{ "version": "0.24.0", "url": "ftp://example.test/a.exe", "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" }""")]
    [InlineData("""{ "version": "0.24.0", "url": "file:///C:/a.exe", "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" }""")]
    [InlineData("""{ "version": "0.24.0", "url": "/relative/a.exe", "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" }""")]
    [InlineData("""{ "version": "0.24.0", "url": "https://example.test/a.exe", "sha256": "abc" }""")]
    [InlineData("""{ "version": "0.24.0", "url": "https://example.test/a.exe", "sha256": "zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz" }""")]
    [InlineData("""{ "version": "0.24.0", "url": "https://example.test/a.exe" }""")]
    public void Parse_InvalidRequiredFields_Fails(string json)
    {
        Assert.False(UpdateManifestParser.TryParse(json, out UpdateManifest? manifest, out string error));
        Assert.Null(manifest);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("\"size\": 0")]
    [InlineData("\"size\": -1")]
    [InlineData("\"size\": 1.5")]
    [InlineData("\"size\": \"123\"")]
    [InlineData("\"notes\": 123")]
    [InlineData("\"minVersion\": \"bad\"")]
    [InlineData("\"minVersion\": 123")]
    [InlineData("\"force\": \"true\"")]
    [InlineData("\"publishedAt\": 123")]
    public void Parse_InvalidOptionalFields_Fails(string extra)
    {
        string json = $$"""{ "version": "0.24.0", "url": "https://example.test/a.exe", "sha256": "{{Sha()}}", {{extra}} }""";
        Assert.False(UpdateManifestParser.TryParse(json, out UpdateManifest? manifest, out string error));
        Assert.Null(manifest);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void Parse_NotesTooLong_Fails()
    {
        string notes = new string('n', UpdateManifestParser.MaxNotesLength + 1);
        string json = $$"""{ "version": "0.24.0", "url": "https://example.test/a.exe", "sha256": "{{Sha()}}", "notes": "{{notes}}" }""";
        Assert.False(UpdateManifestParser.TryParse(json, out _, out _));
    }

    [Theory]
    [InlineData("0.23.0", "0.23.0", null, UpdateAvailability.UpToDate)]
    [InlineData("0.23.0", "0.22.9", null, UpdateAvailability.UpToDate)]
    [InlineData("0.23.0", "0.23.1", null, UpdateAvailability.Available)]
    [InlineData("0.23.0", "0.24.0", null, UpdateAvailability.Available)]
    [InlineData("0.23.0", "0.23.1", "", UpdateAvailability.Available)]
    [InlineData("0.23.0", "0.23.1", "0.23.1", UpdateAvailability.Skipped)]
    [InlineData("0.23.0", "0.23.1", "0.23.1.0", UpdateAvailability.Skipped)]
    [InlineData("0.23.0", "0.23.1", "0.23.0", UpdateAvailability.Available)]
    [InlineData("0.23.0", "0.24.0", "0.23.1", UpdateAvailability.Available)]
    [InlineData("0.23.0", "0.24.0", "invalid", UpdateAvailability.Available)]
    [InlineData("0.23.0.0", "0.23.1", "0.23.1", UpdateAvailability.Skipped)]
    public void VersionRules_Evaluate(string current, string latest, string? skipped, UpdateAvailability expected)
    {
        var manifest = new UpdateManifest(latest, "https://example.test/a.exe", Sha(), null, "", null, false, null);
        Assert.Equal(expected, UpdateVersionRules.Evaluate(manifest, current, skipped));
    }

    [Fact]
    public void VersionRules_Evaluate_InvalidVersionThrows()
    {
        var manifest = new UpdateManifest("bad", "https://example.test/a.exe", Sha(), null, "", null, false, null);
        Assert.Throws<ArgumentException>(() => UpdateVersionRules.Evaluate(manifest, "0.23.0", null));
        var valid = new UpdateManifest("0.24.0", "https://example.test/a.exe", Sha(), null, "", null, false, null);
        Assert.Throws<ArgumentException>(() => UpdateVersionRules.Evaluate(valid, "bad", null));
    }

    [Theory]
    [InlineData("0.20.0", "0.20.0", false)]
    [InlineData("0.19.9", "0.20.0", true)]
    [InlineData("0.23.0", "0.20.0", false)]
    [InlineData("0.21.0", null, false)]
    [InlineData("0.21.0", "", false)]
    [InlineData("0.21.0", "bad", false)]
    public void VersionRules_IsBelowMinimum(string current, string? minimum, bool expected)
    {
        Assert.Equal(expected, UpdateVersionRules.IsBelowMinimum(current, minimum));
    }
}

public class V23UpdateVerifierTests
{
    [Theory]
    [InlineData("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")]
    [InlineData("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")]
    [InlineData("  ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad  ")]
    public void IsValidSha256Hex_Valid(string value)
    {
        Assert.True(UpdateVerifier.IsValidSha256Hex(value));
        Assert.NotNull(UpdateVerifier.NormalizeSha256Hex(value));
        Assert.Equal(64, UpdateVerifier.NormalizeSha256Hex(value)!.Length);
        Assert.Equal(UpdateVerifier.NormalizeSha256Hex(value)!.ToLowerInvariant(), UpdateVerifier.NormalizeSha256Hex(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015a")]
    [InlineData("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad0")]
    [InlineData("zz7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")]
    public void IsValidSha256Hex_Invalid(string? value)
    {
        Assert.False(UpdateVerifier.IsValidSha256Hex(value));
        Assert.Null(UpdateVerifier.NormalizeSha256Hex(value));
    }

    [Fact]
    public void ComputeSha256Hex_KnownVector()
    {
        const string expected = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
        byte[] bytes = Encoding.ASCII.GetBytes("abc");
        Assert.Equal(expected, UpdateVerifier.ComputeSha256Hex(bytes));
        Assert.Equal(expected, UpdateVerifier.ComputeSha256Hex((ReadOnlySpan<byte>)bytes));
        using var stream = new MemoryStream(bytes);
        Assert.Equal(expected, UpdateVerifier.ComputeSha256Hex(stream));
        string path = Path.Combine(Path.GetTempPath(), "xhai-v23-verify-" + Guid.NewGuid().ToString("N") + ".bin");
        try
        {
            File.WriteAllBytes(path, bytes);
            Assert.Equal(expected, UpdateVerifier.ComputeFileSha256Hex(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void VerifyBytes_ChecksSizeAndHashCaseInsensitively()
    {
        byte[] data = Encoding.UTF8.GetBytes("update-package-bytes");
        string hash = UpdateVerifier.ComputeSha256Hex(data);
        Assert.True(UpdateVerifier.VerifyBytes(data, data.Length, hash, out string error), error);
        Assert.True(UpdateVerifier.VerifyBytes(data, data.Length, hash.ToUpperInvariant(), out error), error);
        Assert.True(UpdateVerifier.VerifyBytes(data, null, hash, out error), error);

        Assert.False(UpdateVerifier.VerifyBytes(data, data.Length + 1, hash, out error));
        Assert.Contains("大小", error);
        Assert.False(UpdateVerifier.VerifyBytes(data, data.Length, new string('0', 64), out error));
        Assert.Contains("SHA-256", error);
        Assert.False(UpdateVerifier.VerifyBytes(data, data.Length, "bad", out error));
        Assert.False(UpdateVerifier.VerifyBytes(data, data.Length, null, out error));
    }

    [Fact]
    public void VerifyFile_ChecksSizeAndHash()
    {
        string path = Path.Combine(Path.GetTempPath(), "xhai-v23-verify-" + Guid.NewGuid().ToString("N") + ".bin");
        try
        {
            byte[] data = Enumerable.Range(0, 257).Select(i => (byte)i).ToArray();
            File.WriteAllBytes(path, data);
            string hash = UpdateVerifier.ComputeSha256Hex(data);
            Assert.True(UpdateVerifier.VerifyFile(path, data.Length, hash, out string error), error);
            Assert.True(UpdateVerifier.VerifyFile(path, data.Length, hash.ToUpperInvariant(), out error), error);
            Assert.True(UpdateVerifier.VerifyFile(path, null, hash, out error), error);

            Assert.False(UpdateVerifier.VerifyFile(path, data.Length + 1, hash, out error));
            Assert.Contains("大小", error);
            Assert.False(UpdateVerifier.VerifyFile(path, data.Length, new string('f', 64), out error));
            Assert.Contains("SHA-256", error);
            Assert.False(UpdateVerifier.VerifyFile(path, data.Length, "not-hex", out error));
            Assert.False(UpdateVerifier.VerifyFile(path + ".missing", data.Length, hash, out error));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void UpdateService_BuildInstallerFileName_UsesUrlFileNameAndFallback()
    {
        var manifest = new UpdateManifest("0.24.0", "https://github.com/chengshx/xhai-screen-capture/releases/download/v0.24.0/XhaiScreenCapture-Setup-0.24.0.exe", new string('a', 64), 1, "", null, false, null);
        Assert.Equal("XhaiScreenCapture-Setup-0.24.0.exe", UpdateService.BuildInstallerFileName(manifest));

        var fallback = new UpdateManifest("0.24.0", "https://example.test/", new string('a', 64), 1, "", null, false, null);
        Assert.Equal("XhaiScreenCapture-Setup-0.24.0.exe", UpdateService.BuildInstallerFileName(fallback));
    }
}

public class V23UpdateLaunchArgsTests
{
    [Fact]
    public void BuildAndParse_AfterUpdate()
    {
        Assert.Equal("--after-update", UpdateLaunchArgs.BuildAfterUpdateArgument(null));
        Assert.Equal("--after-update", UpdateLaunchArgs.BuildAfterUpdateArgument("  "));
        Assert.Equal("--after-update=0.23.1", UpdateLaunchArgs.BuildAfterUpdateArgument(" 0.23.1 "));

        Assert.True(UpdateLaunchArgs.TryParseAfterUpdate(new[] { "--after-update" }, out string? bare));
        Assert.Equal(string.Empty, bare);
        Assert.True(UpdateLaunchArgs.TryParseAfterUpdate(new[] { "--foo", "--after-update=0.23.1", "--bar" }, out string? version));
        Assert.Equal("0.23.1", version);
        Assert.True(UpdateLaunchArgs.TryParseAfterUpdate(new[] { "--AFTER-UPDATE=\"0.23.0\"" }, out string? quoted));
        Assert.Equal("0.23.0", quoted);
        Assert.False(UpdateLaunchArgs.TryParseAfterUpdate(new[] { "--after-update-failed=x", "--other" }, out string? none));
        Assert.Null(none);
    }

    [Fact]
    public void BuildAndParse_AfterUpdateFailed()
    {
        Assert.Equal("--after-update-failed", UpdateLaunchArgs.BuildAfterUpdateFailedArgument(""));
        Assert.Equal(@"--after-update-failed=C:\Temp\setup.exe", UpdateLaunchArgs.BuildAfterUpdateFailedArgument(@"C:\Temp\setup.exe"));

        Assert.True(UpdateLaunchArgs.TryParseAfterUpdateFailed(new[] { "--after-update-failed=C:\\Program Files\\x\\setup.exe" }, out string? path));
        Assert.Equal(@"C:\Program Files\x\setup.exe", path);
        Assert.True(UpdateLaunchArgs.TryParseAfterUpdateFailed(new[] { "--AFTER-UPDATE-FAILED=\"C:\\Program Files\\x\\setup.exe\"" }, out string? quoted));
        Assert.Equal(@"C:\Program Files\x\setup.exe", quoted);
        Assert.False(UpdateLaunchArgs.TryParseAfterUpdateFailed(new[] { "--after-update=0.23.1" }, out string? none));
        Assert.Null(none);
    }
}

public class V23UpdatePathAndLocalizationTests
{
    [Fact]
    public void StoragePaths_UpdateDirectory_DiffersForPortableAndInstalled()
    {
        string root = Path.Combine(Path.GetTempPath(), "xhai-v23-paths-" + Guid.NewGuid().ToString("N"));
        string appData = Path.Combine(root, "appdata");
        string localAppData = Path.Combine(root, "localappdata");
        string temp = Path.Combine(root, "temp");
        string exeDir = Path.Combine(root, "app");
        try
        {
            Directory.CreateDirectory(exeDir);
            AppStoragePaths installed = PortableStorage.Resolve(exeDir, appData, localAppData, temp, _ => false);
            Assert.Equal(Path.Combine(temp, "XhaiScreenCapture", "update"), installed.UpdateDirectory);

            File.WriteAllBytes(Path.Combine(exeDir, PortableStorage.PortableMarkerFileName), Array.Empty<byte>());
            AppStoragePaths portable = PortableStorage.Resolve(exeDir, appData, localAppData, temp);
            Assert.Equal(Path.Combine(exeDir, "XhaiScreenCapture-data", "update"), portable.UpdateDirectory);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Fact]
    public void UpdateStrings_EnglishTable_HasTranslations()
    {
        UiLanguage previous = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.Equal("Update Now", Loc.T("立即更新"));
            Assert.Equal("Later", Loc.T("稍后"));
            Assert.Equal("Skip This Version", Loc.T("跳过此版本"));
            Assert.Equal("Check for updates…", Loc.T("检查更新…"));
            Assert.Equal("Portable update", Loc.T("便携版更新"));
            Assert.Equal("Update package verification failed", Loc.T("更新包校验失败"));
            Assert.Equal("Check for Updates Now", Loc.T("立即检查更新"));
            Assert.Equal("New version 0.24.0 available (current 0.23.0)", Loc.F($"发现新版本 {"0.24.0"}（当前 {"0.23.0"}）"));
            Assert.Equal("Downloaded 1.00 MB / 2.00 MB", Loc.F($"已下载 {"1.00 MB"} / {"2.00 MB"}"));
            Assert.Equal("Updated to 0.23.0", Loc.F($"已更新到 {"0.23.0"}"));
        }
        finally
        {
            Loc.SetLanguage(previous);
        }

        Assert.Equal("立即更新", Loc.T("立即更新"));
    }

    [Fact]
    public void FeatureCatalog_IncludesOnlineUpdate()
    {
        Assert.Contains("在线自动更新", FeatureCatalog.AllText, StringComparison.Ordinal);
        Assert.Contains("GitHub Releases", FeatureCatalog.AllText, StringComparison.Ordinal);
        Assert.Contains("latest.json", FeatureCatalog.AllText, StringComparison.Ordinal);
        Assert.Contains("SHA-256", FeatureCatalog.AllText, StringComparison.Ordinal);
        Assert.Contains("24 小时", FeatureCatalog.AllText, StringComparison.Ordinal);
    }

    [Fact]
    public void UpdateDialogs_FormatSize()
    {
        Assert.Equal("512 B", UpdateDialogs.FormatSize(512));
        Assert.Equal("1.0 KB", UpdateDialogs.FormatSize(1024));
        Assert.Equal("1.50 MB", UpdateDialogs.FormatSize(1024 * 1024 + 512 * 1024));
    }
}
