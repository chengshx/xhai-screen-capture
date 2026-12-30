using System.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.PixelFormats;
using XhaiScreenCapture.App.Gif;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Gif;
using XhaiScreenCapture.Core.History;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Tests;

public class V22GifSettingsTests
{
    [Fact]
    public void Defaults_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;
        Assert.Equal("Ctrl+Alt+G", AppSettings.DefaultGifHotkey);
        Assert.Equal("Ctrl+Alt+G", d.GifHotkey);
        Assert.Equal(10, d.GifFps);
        Assert.Equal(30, d.GifMaxSeconds);
        Assert.Equal(100, d.GifScalePercent);
        Assert.Equal(new[] { 5, 10, 15 }, AppSettings.GifFpsOptions.ToArray());
        Assert.Equal(new[] { 10, 30, 60 }, AppSettings.GifMaxSecondsOptions.ToArray());
        Assert.Equal(new[] { 100, 75, 50 }, AppSettings.GifScalePercentOptions.ToArray());
        Assert.True(AppSettings.IsValidGifFps(5));
        Assert.True(AppSettings.IsValidGifFps(10));
        Assert.True(AppSettings.IsValidGifFps(15));
        Assert.False(AppSettings.IsValidGifFps(12));
        Assert.True(AppSettings.IsValidGifMaxSeconds(60));
        Assert.False(AppSettings.IsValidGifMaxSeconds(20));
        Assert.True(AppSettings.IsValidGifScalePercent(50));
        Assert.False(AppSettings.IsValidGifScalePercent(80));
    }

    [Fact]
    public void Parse_LegacyV021WithoutGifFields_UsesDefaultsWithoutWarnings()
    {
        const string legacy = """
        {
          "settingsVersion": 2,
          "hotkey": "Alt+A",
          "uiFont": "等线",
          "themeMode": "dark",
          "uiLanguage": "en-US",
          "captureSaveHotkey": "Ctrl+Alt+S",
          "capturePinHotkey": "Ctrl+Alt+P",
          "captureOcrHotkey": "Ctrl+Alt+O"
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.Equal("Ctrl+Alt+G", result.Settings.GifHotkey);
        Assert.Equal(10, result.Settings.GifFps);
        Assert.Equal(30, result.Settings.GifMaxSeconds);
        Assert.Equal(100, result.Settings.GifScalePercent);
        Assert.Equal("Ctrl+Alt+O", result.Settings.CaptureOcrHotkey);
    }

    [Fact]
    public void Parse_ValidGifFields_Normalizes()
    {
        const string json = """
        {
          "gifHotkey": "  ctrl+shift+g  ",
          "gifFps": 15,
          "gifMaxSeconds": 60,
          "gifScale": 75
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(json);
        Assert.Empty(result.Warnings);
        Assert.Equal("Ctrl+Shift+G", result.Settings.GifHotkey);
        Assert.Equal(15, result.Settings.GifFps);
        Assert.Equal(60, result.Settings.GifMaxSeconds);
        Assert.Equal(75, result.Settings.GifScalePercent);
    }

    [Fact]
    public void Parse_EmptyGifHotkey_DisablesWithoutWarning()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "gifHotkey": "   " }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(string.Empty, result.Settings.GifHotkey);
    }

    [Theory]
    [InlineData("\"not-a-hotkey\"")]
    [InlineData("123")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_InvalidGifHotkey_FallsBackToDefaultWithWarning(string jsonValue)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "gifHotkey": {{jsonValue}} }""");
        Assert.Equal("Ctrl+Alt+G", result.Settings.GifHotkey);
        Assert.Contains(result.Warnings, w => w.Contains("gifHotkey", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"gifFps\": 7")]
    [InlineData("\"gifFps\": \"10\"")]
    [InlineData("\"gifFps\": 0")]
    [InlineData("\"gifFps\": true")]
    public void Parse_InvalidGifFps_FallsBackTo10WithWarning(string fragment)
    {
        SettingsParseResult result = SettingsCodec.Parse("{" + fragment + "}");
        Assert.Equal(10, result.Settings.GifFps);
        Assert.Contains(result.Warnings, w => w.Contains("gifFps", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"gifMaxSeconds\": 5")]
    [InlineData("\"gifMaxSeconds\": 45")]
    [InlineData("\"gifMaxSeconds\": \"30\"")]
    [InlineData("\"gifMaxSeconds\": null")]
    public void Parse_InvalidGifMaxSeconds_FallsBackTo30WithWarning(string fragment)
    {
        SettingsParseResult result = SettingsCodec.Parse("{" + fragment + "}");
        Assert.Equal(30, result.Settings.GifMaxSeconds);
        Assert.Contains(result.Warnings, w => w.Contains("gifMaxSeconds", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("\"gifScale\": 80")]
    [InlineData("\"gifScale\": 0")]
    [InlineData("\"gifScale\": \"50\"")]
    [InlineData("\"gifScale\": false")]
    public void Parse_InvalidGifScale_FallsBackTo100WithWarning(string fragment)
    {
        SettingsParseResult result = SettingsCodec.Parse("{" + fragment + "}");
        Assert.Equal(100, result.Settings.GifScalePercent);
        Assert.Contains(result.Warnings, w => w.Contains("gifScale", StringComparison.Ordinal));
    }

    [Fact]
    public void SerializeAndParse_RoundTrip()
    {
        AppSettings settings = AppSettings.Default with
        {
            GifHotkey = "Ctrl+Shift+G",
            GifFps = 15,
            GifMaxSeconds = 10,
            GifScalePercent = 75,
        };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"gifHotkey\": \"Ctrl+Shift+G\"", json);
        Assert.Contains("\"gifFps\": 15", json);
        Assert.Contains("\"gifMaxSeconds\": 10", json);
        Assert.Contains("\"gifScale\": 75", json);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal("Ctrl+Shift+G", parsed.Settings.GifHotkey);
        Assert.Equal(15, parsed.Settings.GifFps);
        Assert.Equal(10, parsed.Settings.GifMaxSeconds);
        Assert.Equal(75, parsed.Settings.GifScalePercent);
    }

    [Fact]
    public void Serialize_InvalidModelValues_NormalizeToDefaults()
    {
        AppSettings bad = AppSettings.Default with
        {
            GifHotkey = "garbage",
            GifFps = 99,
            GifMaxSeconds = 5,
            GifScalePercent = 80,
        };
        SettingsParseResult parsed = SettingsCodec.Parse(SettingsCodec.Serialize(bad));
        Assert.Empty(parsed.Warnings);
        Assert.Equal("Ctrl+Alt+G", parsed.Settings.GifHotkey);
        Assert.Equal(10, parsed.Settings.GifFps);
        Assert.Equal(30, parsed.Settings.GifMaxSeconds);
        Assert.Equal(100, parsed.Settings.GifScalePercent);
    }
}

public class V22GifRulesTests
{
    [Theory]
    [InlineData(800, 480, 100, 800, 480)]
    [InlineData(800, 480, 75, 600, 360)]
    [InlineData(800, 480, 50, 400, 240)]
    [InlineData(101, 51, 50, 51, 26)]
    [InlineData(1, 1, 50, 1, 1)]
    public void ComputeOutputSize_ScalesWithIntegerPixels(int sw, int sh, int scale, int ew, int eh)
    {
        Assert.Equal((ew, eh), GifRecordingRules.ComputeOutputSize(sw, sh, scale));
    }

    [Fact]
    public void ComputeOutputSize_RejectsInvalidArguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GifRecordingRules.ComputeOutputSize(0, 10, 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => GifRecordingRules.ComputeOutputSize(10, -1, 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => GifRecordingRules.ComputeOutputSize(10, 10, 80));
    }

    [Theory]
    [InlineData(100.0, 10)]
    [InlineData(66.7, 7)]
    [InlineData(33.3, 3)]
    [InlineData(0.0, 2)]
    [InlineData(-5.0, 2)]
    [InlineData(double.NaN, 2)]
    [InlineData(4.0, 2)]
    public void ToDelayCentiseconds_RoundsAndMinimum2(double ms, int expected)
    {
        Assert.Equal(expected, GifRecordingRules.ToDelayCentiseconds(ms));
    }

    [Theory]
    [InlineData(0.0, "00:00.0")]
    [InlineData(3200.0, "00:03.2")]
    [InlineData(59949.0, "00:59.9")]
    [InlineData(60000.0, "01:00.0")]
    [InlineData(-10.0, "00:00.0")]
    public void FormatElapsed_UsesTenths(double ms, string expected)
    {
        Assert.Equal(expected, GifRecordingRules.FormatElapsed(ms));
    }

    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1023L, "1023 B")]
    [InlineData(1536L, "1.5 KB")]
    [InlineData(1572864L, "1.5 MB")]
    public void FormatBytes_ShortUnits(long bytes, string expected)
    {
        Assert.Equal(expected, GifRecordingRules.FormatBytes(bytes));
    }

    [Fact]
    public void FrameAccumulator_MergesDuplicatesAndExtendsPreviousDuration()
    {
        var acc = new GifFrameAccumulator(2, 2);
        byte[] a = Solid(2, 2, 0, 0, 255);
        byte[] b = Solid(2, 2, 255, 0, 0);
        Assert.Equal(GifAppendOutcome.Appended, acc.Append(a, 0));
        Assert.Equal(GifAppendOutcome.Duplicate, acc.Append(Solid(2, 2, 0, 0, 255), 100));
        Assert.Equal(GifAppendOutcome.Appended, acc.Append(b, 200));
        Assert.Equal(GifAppendOutcome.Duplicate, acc.Append(Solid(2, 2, 255, 0, 0), 300));
        Assert.Equal(2, acc.FrameCount);
        Assert.Equal(2, acc.DuplicateCount);
        Assert.Equal(32, acc.MemoryBytes);

        GifTimeline timeline = acc.Finalize(400);
        Assert.Equal(2, timeline.Frames.Count);
        Assert.Equal(2, timeline.RawFoldCount);
        Assert.Equal(20, timeline.Frames[0].DelayCentiseconds);
        Assert.Equal(20, timeline.Frames[1].DelayCentiseconds);
        Assert.Equal(400, timeline.DurationMs);
        Assert.Equal(2, timeline.Width);
        Assert.Equal(2, timeline.Height);
    }

    [Fact]
    public void FrameAccumulator_UsesActualTimestampsForEachFrame()
    {
        var acc = new GifFrameAccumulator(1, 1);
        Assert.Equal(GifAppendOutcome.Appended, acc.Append(Solid(1, 1, 0, 0, 1), 0));
        Assert.Equal(GifAppendOutcome.Appended, acc.Append(Solid(1, 1, 0, 0, 2), 100));
        Assert.Equal(GifAppendOutcome.Appended, acc.Append(Solid(1, 1, 0, 0, 3), 250));
        GifTimeline timeline = acc.Finalize(400);
        Assert.Equal(new[] { 10, 15, 15 }, timeline.Frames.Select(f => f.DelayCentiseconds).ToArray());
        Assert.Equal(400, timeline.DurationMs);
    }

    [Fact]
    public void FrameAccumulator_EnforcesFrameAndMemoryLimits()
    {
        var frameLimiter = new GifFrameAccumulator(1, 1, maxFrames: 2);
        Assert.Equal(GifAppendOutcome.Appended, frameLimiter.Append(Solid(1, 1, 1, 1, 1), 0));
        Assert.Equal(GifAppendOutcome.Appended, frameLimiter.Append(Solid(1, 1, 2, 2, 2), 100));
        Assert.Equal(GifAppendOutcome.FrameLimitReached, frameLimiter.Append(Solid(1, 1, 3, 3, 3), 200));
        Assert.Equal(2, frameLimiter.FrameCount);

        var memoryLimiter = new GifFrameAccumulator(100, 100, maxFrames: 300, maxBytes: 70_000);
        Assert.Equal(GifAppendOutcome.Appended, memoryLimiter.Append(Solid(100, 100, 1, 1, 1), 0));
        Assert.Equal(GifAppendOutcome.MemoryLimitReached, memoryLimiter.Append(Solid(100, 100, 2, 2, 2), 100));
        Assert.Equal(1, memoryLimiter.FrameCount);
        Assert.Equal(40_000, memoryLimiter.MemoryBytes);
    }

    [Fact]
    public void FrameAccumulator_RejectsInvalidAndHandlesEmpty()
    {
        var acc = new GifFrameAccumulator(2, 2);
        Assert.Equal(GifAppendOutcome.Invalid, acc.Append(null, 0));
        Assert.Equal(GifAppendOutcome.Invalid, acc.Append(new byte[3], 0));
        Assert.Equal(GifAppendOutcome.Invalid, acc.Append(Solid(2, 2, 0, 0, 0), double.NaN));
        GifTimeline empty = acc.Finalize(100);
        Assert.Empty(empty.Frames);
        Assert.Equal(0, empty.DurationMs);
        Assert.Equal(2, empty.Width);
    }

    [Fact]
    public void FrameAccumulator_StopBeforeLastTimestamp_ClampsToMinimumDelay()
    {
        var acc = new GifFrameAccumulator(1, 1);
        acc.Append(Solid(1, 1, 0, 0, 1), 100);
        acc.Append(Solid(1, 1, 0, 0, 2), 200);
        GifTimeline timeline = acc.Finalize(150);
        Assert.Equal(10, timeline.Frames[0].DelayCentiseconds);
        Assert.Equal(2, timeline.Frames[1].DelayCentiseconds);
    }

    private static byte[] Solid(int width, int height, byte b, byte g, byte r)
    {
        byte[] data = new byte[width * height * 4];
        for (int i = 0; i < data.Length; i += 4)
        {
            data[i] = b;
            data[i + 1] = g;
            data[i + 2] = r;
            data[i + 3] = 255;
        }

        return data;
    }
}

public class V22GifEncodingAndHistoryTests
{
    private static byte[] SolidBgra(int width, int height, byte b, byte g, byte r)
    {
        byte[] data = new byte[width * height * 4];
        for (int i = 0; i < data.Length; i += 4)
        {
            data[i] = b;
            data[i + 1] = g;
            data[i + 2] = r;
            data[i + 3] = 255;
        }

        return data;
    }

    [Fact]
    public void Encode_DecodesWithImageSharp_MetadataAndPixels()
    {
        int width = 64;
        int height = 48;
        byte[] red = SolidBgra(width, height, 0, 0, 255);
        byte[] blue = SolidBgra(width, height, 255, 0, 0);
        byte[] gif = GifEncoderService.Encode(
            new[] { new GifTimedFrame(red, 10), new GifTimedFrame(blue, 7) },
            width,
            height);

        Assert.True(gif.Length > 30);
        Assert.Equal((byte)'G', gif[0]);
        Assert.Equal((byte)'I', gif[1]);
        Assert.Equal((byte)'F', gif[2]);
        Assert.Equal((byte)'8', gif[3]);

        using Image<Rgba32> image = Image.Load<Rgba32>(gif);
        Assert.Equal(width, image.Width);
        Assert.Equal(height, image.Height);
        Assert.Equal(2, image.Frames.Count);
        Assert.Equal(0, image.Metadata.GetGifMetadata().RepeatCount);
        Assert.Equal(10, image.Frames.RootFrame.Metadata.GetGifMetadata().FrameDelay);
        Assert.Equal(7, image.Frames[1].Metadata.GetGifMetadata().FrameDelay);
        using Image<Rgba32> frame0 = image.Frames.CloneFrame(0);
        using Image<Rgba32> frame1 = image.Frames.CloneFrame(1);
        Assert.True(frame0[0, 0].R > 200 && frame0[0, 0].B < 60);
        Assert.True(frame1[0, 0].B > 200 && frame1[0, 0].R < 60);
        Assert.NotEqual(frame0[0, 0], frame1[0, 0]);
    }

    [Fact]
    public void Encode_SingleFrame_Works()
    {
        byte[] gif = GifEncoderService.Encode(new[] { new GifTimedFrame(SolidBgra(4, 4, 1, 2, 3), 20) }, 4, 4);
        using Image<Rgba32> image = Image.Load<Rgba32>(gif);
        Assert.Single(image.Frames);
        Assert.Equal(20, image.Frames.RootFrame.Metadata.GetGifMetadata().FrameDelay);
    }

    [Fact]
    public void Encode_InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentException>(() => GifEncoderService.Encode(Array.Empty<GifTimedFrame>(), 4, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => GifEncoderService.Encode(new[] { new GifTimedFrame(SolidBgra(4, 4, 0, 0, 0), 10) }, 0, 4));
        Assert.Throws<ArgumentException>(() => GifEncoderService.Encode(new[] { new GifTimedFrame(new byte[8], 10) }, 4, 4));
    }

    [Theory]
    [InlineData("zh-CN", "动图", "动图_20261230_103000.gif")]
    [InlineData("en-US", "GIF", "GIF_20261230_103000.gif")]
    public void GifFileName_FollowsLanguageAndTemplate(string language, string typeLabel, string expected)
    {
        UiLanguage original = Loc.Language;
        try
        {
            Loc.SetLanguage(language == "en-US" ? UiLanguage.EnUs : UiLanguage.ZhCn);
            Assert.Equal(typeLabel, CaptureNaming.GetTypeLabel(CaptureFileType.Gif));
            DateTime t = new(2026, 12, 30, 10, 30, 0);
            Assert.Equal(expected, CaptureNaming.FormatGifFileName(t, null, 1, 800, 600));
            Assert.Equal(typeLabel + "_7.gif", CaptureNaming.FormatGifFileName(t, "{type}_{seq}.png", 7, 800, 600));
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }

    [Fact]
    public void ResolveUniquePath_PreservesGifExtension()
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { @"C:\out\动图_1.gif", @"C:\out\动图_1_2.gif" };
        string resolved = AutoActionPolicy.ResolveUniquePath(@"C:\out", "动图_1.gif", existing.Contains);
        Assert.Equal(@"C:\out\动图_1_3.gif", resolved);
    }

    [Fact]
    public void HistoryStore_AddGif_StoresThumbnailAndGif_AndDeletesBoth()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v22-history-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var store = new ScreenshotHistoryStore(dir);
            byte[] png = MakePng(4, 4);
            byte[] gif = GifEncoderService.Encode(new[] { new GifTimedFrame(SolidBgra(4, 4, 10, 20, 30), 10) }, 4, 4);
            DateTimeOffset t = new(2026, 12, 30, 10, 30, 0, TimeSpan.Zero);
            HistoryAddResult add = store.AddGif(png, gif, HistorySource.Gif, t, enabled: true);
            Assert.True(add.Added, add.Error);
            Assert.NotNull(add.Entry);
            Assert.Equal(HistorySource.Gif, add.Entry!.Source);
            Assert.Equal(4, add.Entry.Width);
            Assert.Equal(4, add.Entry.Height);
            Assert.EndsWith(".png", add.Entry.FileName);
            Assert.EndsWith(".gif", add.Entry.GifFileName);
            Assert.True(store.TryGetPngPath(add.Entry, out string pngPath));
            Assert.True(store.TryGetGifPath(add.Entry, out string gifPath));
            Assert.True(File.Exists(pngPath));
            Assert.True(File.Exists(gifPath));
            Assert.Equal(gif, File.ReadAllBytes(gifPath));

            HistoryLoadResult loaded = store.Load();
            Assert.Single(loaded.Entries);
            HistoryEntry loadedEntry = loaded.Entries[0];
            Assert.Equal(HistorySource.Gif, loadedEntry.Source);
            Assert.Equal(add.Entry.GifFileName, loadedEntry.GifFileName);

            // 索引重建仍能关联同基名 GIF 文件
            File.Delete(Path.Combine(dir, ScreenshotHistoryStore.IndexFileName));
            HistoryLoadResult rebuilt = store.Load();
            Assert.Single(rebuilt.Entries);
            Assert.Equal(HistorySource.Gif, rebuilt.Entries[0].Source);
            Assert.Equal(add.Entry.GifFileName, rebuilt.Entries[0].GifFileName);

            Assert.True(store.Delete(add.Entry.Id));
            Assert.False(File.Exists(pngPath));
            Assert.False(File.Exists(gifPath));
            Assert.Empty(store.Load().Entries);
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
    public void HistoryStore_Clear_RemovesGifSidecars()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v22-history-clear-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var store = new ScreenshotHistoryStore(dir);
            byte[] png = MakePng(4, 4);
            byte[] gif = GifEncoderService.Encode(new[] { new GifTimedFrame(SolidBgra(4, 4, 10, 20, 30), 10) }, 4, 4);
            HistoryEntry entry = store.AddGif(png, gif, HistorySource.Gif, DateTimeOffset.Now, true).Entry!;
            Assert.True(store.TryGetGifPath(entry, out string gifPath));
            Assert.True(File.Exists(gifPath));
            store.Clear();
            Assert.False(File.Exists(gifPath));
            Assert.Empty(Directory.GetFiles(dir, "*.png"));
            Assert.Empty(Directory.GetFiles(dir, "*.gif"));
            Assert.Empty(store.Load().Entries);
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
    public void HistoryStore_AddGif_InvalidData_ReturnsError()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v22-history-bad-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var store = new ScreenshotHistoryStore(dir);
            byte[] png = MakePng(4, 4);
            Assert.False(store.AddGif(png, null, HistorySource.Gif, DateTimeOffset.Now, true).Added);
            Assert.False(store.AddGif(png, new byte[] { 1, 2, 3 }, HistorySource.Gif, DateTimeOffset.Now, true).Added);
            Assert.False(store.AddGif(null, GifEncoderService.Encode(new[] { new GifTimedFrame(SolidBgra(4, 4, 0, 0, 0), 10) }, 4, 4), HistorySource.Gif, DateTimeOffset.Now, true).Added);
            Assert.True(store.AddGif(png, GifEncoderService.Encode(new[] { new GifTimedFrame(SolidBgra(4, 4, 0, 0, 0), 10) }, 4, 4), HistorySource.Gif, DateTimeOffset.Now, enabled: false).Disabled);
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
    public void HistorySources_RoundTripGif()
    {
        Assert.Equal("gif", HistorySources.ToSettingsValue(HistorySource.Gif));
        Assert.True(HistorySources.TryParse("GIF", out HistorySource source));
        Assert.Equal(HistorySource.Gif, source);
    }

    private static byte[] MakePng(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height);
        using var ms = new MemoryStream();
        image.SaveAsPng(ms);
        return ms.ToArray();
    }
}

public class V22GifHotkeyTests
{
    private static HotkeyGesture K(string text)
    {
        Assert.True(HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out _), text);
        return gesture;
    }

    [Fact]
    public void FindConflict_SevenHotkeys_DetectsGifConflict()
    {
        HotkeyGesture p = K("Alt+A");
        HotkeyGesture fs = K("Ctrl+Alt+A");
        HotkeyGesture gif = K("Ctrl+Alt+G");
        Assert.Null(HotkeySetRules.FindConflict(p, fs, null, null, null, null, gif));
        string? conflict = HotkeySetRules.FindConflict(p, fs, null, null, null, null, p);
        Assert.NotNull(conflict);
        Assert.Contains("GIF 录屏热键", conflict);
        Assert.Contains("截图热键", conflict);
        Assert.NotNull(HotkeySetRules.FindConflict(p, fs, null, null, null, gif, gif));
    }

    [Fact]
    public void FindConflictForSlot_Gif_DetectsOtherSlot()
    {
        HotkeyGesture p = K("Alt+A");
        HotkeyGesture gif = K("Ctrl+Alt+G");
        HotkeyConflict? conflict = HotkeySetRules.FindConflictForSlot(HotkeySlot.Gif, p, null, null, gif, null, null, gif);
        Assert.NotNull(conflict);
        Assert.Equal(HotkeySlot.QuickSave, conflict!.First);
        Assert.Equal(HotkeySlot.Gif, conflict.Second);
        Assert.Null(HotkeySetRules.FindConflictForSlot(HotkeySlot.Gif, p, null, null, null, null, null, gif));
    }

    [Fact]
    public void BuildTransition_SevenHotkeys_OrdersGifLastAndRollsBack()
    {
        HotkeyGesture p = K("Alt+A");
        HotkeyGesture gifOld = K("Ctrl+Alt+G");
        HotkeyGesture gifNew = K("Ctrl+Shift+G");
        HotkeySetTransition transition = HotkeySetRules.BuildTransition(
            p, true, null, false, null, false, null, false, null, false, null, false, gifOld, true,
            p, null, null, null, null, null, gifNew);
        Assert.True(transition.AnyValueChanged);
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Gif }, transition.UnregisterOrder.ToArray());
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Gif }, transition.RegisterOrder.Select(t => t.Slot).ToArray());
        Assert.Equal(gifNew, transition.RegisterOrder[1].Gesture);
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Gif }, transition.RollbackRegisterOrder.Select(t => t.Slot).ToArray());
        Assert.Equal(gifOld, transition.RollbackRegisterOrder[1].Gesture);

        HotkeySetTransition disabled = HotkeySetRules.BuildTransition(
            p, true, null, false, null, false, null, false, null, false, null, false, gifOld, true,
            p, null, null, null, null, null, null);
        Assert.Equal(new[] { HotkeySlot.Primary }, disabled.RegisterOrder.Select(t => t.Slot).ToArray());
        Assert.Contains(disabled.UnregisterOrder, s => s == HotkeySlot.Gif);
    }

    [Fact]
    public void GifSlot_DisplayNames_FollowLanguage()
    {
        UiLanguage original = Loc.Language;
        try
        {
            Loc.SetLanguage(UiLanguage.ZhCn);
            Assert.Equal("GIF 录屏热键", HotkeySetRules.GetSlotDisplayName(HotkeySlot.Gif));
            Loc.SetLanguage(UiLanguage.EnUs);
            Assert.Equal("GIF recording hotkey", HotkeySetRules.GetSlotDisplayName(HotkeySlot.Gif));
            Assert.Equal("GIF recording hotkey", HotkeySetRules.GetSlotShortName(HotkeySlot.Gif));
            Assert.Equal(7, (int)HotkeySlot.Gif);
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }
}
