using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.History;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

public class V15SettingsTests
{
    [Fact]
    public void Defaults_ForV15Fields_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;
        Assert.True(d.HistoryEnabled);
        Assert.False(d.CopyOnSave);
        Assert.False(d.AutoSaveOnCopy);
        Assert.Equal(MosaicStyle.Pixelate, d.MosaicStyle);
        Assert.Equal(MosaicSize.Medium, d.MosaicSize);
        Assert.Equal(6, MosaicModes.ToBlockPx(MosaicSize.Small));
        Assert.Equal(10, MosaicModes.ToBlockPx(MosaicSize.Medium));
        Assert.Equal(16, MosaicModes.ToBlockPx(MosaicSize.Large));
        Assert.Equal(new[] { MosaicStyle.Pixelate, MosaicStyle.GaussianBlur }, MosaicModes.AllStyles.ToArray());
        Assert.Equal(new[] { MosaicSize.Small, MosaicSize.Medium, MosaicSize.Large }, MosaicModes.AllSizes.ToArray());
    }

    [Fact]
    public void Parse_LegacyV014File_DefaultsNewFieldsWithoutWarnings()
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
          "includeCursor": false,
          "hidePinsOnCapture": false
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.True(result.Settings.HistoryEnabled);
        Assert.False(result.Settings.CopyOnSave);
        Assert.False(result.Settings.AutoSaveOnCopy);
        Assert.Equal(MosaicStyle.Pixelate, result.Settings.MosaicStyle);
        Assert.Equal(MosaicSize.Medium, result.Settings.MosaicSize);
    }

    [Theory]
    [InlineData("true", true, false)]
    [InlineData("false", false, false)]
    [InlineData("1", true, true)]
    [InlineData("\"false\"", true, true)]
    [InlineData("null", true, true)]
    public void Parse_HistoryEnabled_BooleanOrDefaultWithWarning(string raw, bool expected, bool expectWarning)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "historyEnabled": {{raw}} }""");
        Assert.Equal(expected, result.Settings.HistoryEnabled);
        Assert.Equal(expectWarning, result.Warnings.Any(w => w.Contains("historyEnabled", StringComparison.Ordinal)));
        if (expectWarning)
        {
            Assert.Single(result.Warnings);
        }
    }

    [Theory]
    [InlineData("copyOnSave", "true", true)]
    [InlineData("copyOnSave", "false", false)]
    [InlineData("autoSaveOnCopy", "true", true)]
    [InlineData("autoSaveOnCopy", "false", false)]
    public void Parse_AutoActionBooleans_Valid(string key, string raw, bool expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "{{key}}": {{raw}} }""");
        Assert.Empty(result.Warnings);
        AppSettings settings = result.Settings;
        Assert.Equal(expected, key == "copyOnSave" ? settings.CopyOnSave : settings.AutoSaveOnCopy);
    }

    [Theory]
    [InlineData("copyOnSave", "1")]
    [InlineData("autoSaveOnCopy", "\"yes\"")]
    public void Parse_AutoActionBooleans_InvalidFallbackFalseWithWarning(string key, string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "{{key}}": {{raw}} }""");
        var settings = result.Settings;
        Assert.False(key == "copyOnSave" ? settings.CopyOnSave : settings.AutoSaveOnCopy);
        Assert.Contains(result.Warnings, w => w.Contains(key, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("pixelate", MosaicStyle.Pixelate)]
    [InlineData("PIXELATE", MosaicStyle.Pixelate)]
    [InlineData("pixel", MosaicStyle.Pixelate)]
    [InlineData("blur", MosaicStyle.GaussianBlur)]
    [InlineData("BLUR", MosaicStyle.GaussianBlur)]
    [InlineData("gaussian", MosaicStyle.GaussianBlur)]
    [InlineData("gaussianblur", MosaicStyle.GaussianBlur)]
    public void Parse_MosaicStyle_Valid(string raw, MosaicStyle expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "mosaicStyle": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.MosaicStyle);
    }

    [Theory]
    [InlineData("blur2")]
    [InlineData("")]
    [InlineData("123")]
    public void Parse_MosaicStyle_InvalidFallsBackPixelateWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "mosaicStyle": "{{raw}}" }""");
        Assert.Equal(MosaicStyle.Pixelate, result.Settings.MosaicStyle);
        Assert.Contains(result.Warnings, w => w.Contains("mosaicStyle", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_MosaicStyle_WrongTypeFallsBackPixelateWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "mosaicStyle": {{raw}} }""");
        Assert.Equal(MosaicStyle.Pixelate, result.Settings.MosaicStyle);
        Assert.Contains(result.Warnings, w => w.Contains("mosaicStyle", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("small", MosaicSize.Small)]
    [InlineData("SMALL", MosaicSize.Small)]
    [InlineData("medium", MosaicSize.Medium)]
    [InlineData("large", MosaicSize.Large)]
    [InlineData("Large", MosaicSize.Large)]
    public void Parse_MosaicSize_Valid(string raw, MosaicSize expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "mosaicSize": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.MosaicSize);
    }

    [Theory]
    [InlineData("huge")]
    [InlineData("")]
    [InlineData("10")]
    [InlineData("1")]
    [InlineData("true")]
    [InlineData("null")]
    public void Parse_MosaicSize_InvalidFallsBackMediumWithWarning(string raw)
    {
        string value = raw is "true" or "null" or "1" or "10" ? raw : $"\"{raw}\"";
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "mosaicSize": {{value}} }""");
        Assert.Equal(MosaicSize.Medium, result.Settings.MosaicSize);
        Assert.Contains(result.Warnings, w => w.Contains("mosaicSize", StringComparison.Ordinal));
    }

    [Fact]
    public void SerializeAndParse_V15Fields_RoundTrip()
    {
        var settings = new AppSettings
        {
            HistoryEnabled = false,
            CopyOnSave = true,
            AutoSaveOnCopy = true,
            MosaicStyle = MosaicStyle.GaussianBlur,
            MosaicSize = MosaicSize.Large,
        };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"historyEnabled\": false", json);
        Assert.Contains("\"copyOnSave\": true", json);
        Assert.Contains("\"autoSaveOnCopy\": true", json);
        Assert.Contains("\"mosaicStyle\": \"blur\"", json);
        Assert.Contains("\"mosaicSize\": \"large\"", json);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(settings, parsed.Settings);
    }

    [Fact]
    public void Serialize_Default_WritesAllV15FieldsWithDefaults()
    {
        string json = SettingsCodec.Serialize(AppSettings.Default);
        Assert.Contains("\"historyEnabled\": true", json);
        Assert.Contains("\"copyOnSave\": false", json);
        Assert.Contains("\"autoSaveOnCopy\": false", json);
        Assert.Contains("\"mosaicStyle\": \"pixelate\"", json);
        Assert.Contains("\"mosaicSize\": \"medium\"", json);
        Assert.Equal(AppSettings.Default, SettingsCodec.Parse(json).Settings);
    }
}

public class V15MosaicTests
{
    private static byte[] MakePattern(int width, int height)
    {
        var bgra = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = (y * width + x) * 4;
                bool black = ((x / 2) + (y / 2)) % 2 == 0;
                bgra[i] = black ? (byte)10 : (byte)240;      // B
                bgra[i + 1] = black ? (byte)20 : (byte)200;  // G
                bgra[i + 2] = black ? (byte)30 : (byte)180;  // R
                bgra[i + 3] = 123;
            }
        }

        return bgra;
    }

    [Fact]
    public void MosaicModes_MapSizesAndValues()
    {
        Assert.Equal(6, MosaicModes.ToBlockPx(MosaicSize.Small));
        Assert.Equal(10, MosaicModes.ToBlockPx(MosaicSize.Medium));
        Assert.Equal(16, MosaicModes.ToBlockPx(MosaicSize.Large));
        Assert.Equal(MosaicSize.Small, MosaicModes.ToSize(6));
        Assert.Equal(MosaicSize.Medium, MosaicModes.ToSize(10));
        Assert.Equal(MosaicSize.Large, MosaicModes.ToSize(16));
        Assert.Equal(MosaicSize.Small, MosaicModes.ToSize(4));
        Assert.Equal(MosaicSize.Large, MosaicModes.ToSize(100));
        Assert.Equal(MosaicSize.Medium, MosaicModes.ToSize(0));
        Assert.Equal("pixelate", MosaicModes.ToSettingsValue(MosaicStyle.Pixelate));
        Assert.Equal("blur", MosaicModes.ToSettingsValue(MosaicStyle.GaussianBlur));
        Assert.Equal("small", MosaicModes.ToSettingsValue(MosaicSize.Small));
        Assert.Equal("medium", MosaicModes.ToSettingsValue(MosaicSize.Medium));
        Assert.Equal("large", MosaicModes.ToSettingsValue(MosaicSize.Large));
        Assert.True(MosaicModes.TryParseStyle("blur", out MosaicStyle s) && s == MosaicStyle.GaussianBlur);
        Assert.False(MosaicModes.TryParseStyle("nope", out MosaicStyle bad) && bad == MosaicStyle.Pixelate);
        Assert.True(MosaicModes.TryParseSize("large", out MosaicSize z) && z == MosaicSize.Large);
        Assert.False(MosaicModes.TryParseSize("nope", out MosaicSize badSize) && badSize == MosaicSize.Medium);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(10)]
    [InlineData(16)]
    public void Pixelate_BlockSizes_ProduceUniformBlocks(int blockSize)
    {
        const int w = 32, h = 24;
        byte[] source = MakePattern(w, h);
        byte[] result = MosaicPixelator.Pixelate(source, w, h, w * 4, blockSize);
        Assert.Equal(w * h * 4, result.Length);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4;
                int bx = (x / blockSize) * blockSize;
                int by = (y / blockSize) * blockSize;
                int bi = (by * w + bx) * 4;
                Assert.Equal(result[bi], result[i]);
                Assert.Equal(result[bi + 1], result[i + 1]);
                Assert.Equal(result[bi + 2], result[i + 2]);
                Assert.Equal((byte)255, result[i + 3]);
            }
        }
    }

    [Fact]
    public void Pixelate_DifferentSizes_ProduceDifferentOutputs()
    {
        const int w = 48, h = 32;
        byte[] source = MakePattern(w, h);
        byte[] small = MosaicPixelator.Pixelate(source, w, h, w * 4, 6);
        byte[] medium = MosaicPixelator.Pixelate(source, w, h, w * 4, 10);
        byte[] large = MosaicPixelator.Pixelate(source, w, h, w * 4, 16);
        Assert.NotEqual(small, medium);
        Assert.NotEqual(medium, large);
        Assert.NotEqual(small, large);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(10)]
    [InlineData(16)]
    public void GaussianBlur_ProducesTightBgra_WithOpaqueAlpha_AndSmoothsPattern(int radius)
    {
        const int w = 64, h = 48;
        byte[] source = MakePattern(w, h);
        byte[] blurred = MosaicPixelator.GaussianBlur(source, w, h, w * 4, radius);
        Assert.Equal(w * h * 4, blurred.Length);
        for (int i = 3; i < blurred.Length; i += 4)
        {
            Assert.Equal((byte)255, blurred[i]);
        }

        // 模糊后高频棋盘被平滑：相邻像素差异明显小于原图（至少中心区域）。
        long sourceDiff = 0, blurDiff = 0;
        for (int y = 8; y < 40; y++)
        {
            for (int x = 8; x < 56; x++)
            {
                int i = (y * w + x) * 4;
                int right = (y * w + x + 1) * 4;
                sourceDiff += Math.Abs(source[i] - source[right]);
                blurDiff += Math.Abs(blurred[i] - blurred[right]);
            }
        }

        Assert.True(blurDiff < sourceDiff / 2, $"blurDiff={blurDiff} sourceDiff={sourceDiff}");
        // 输出确实不同于原图
        Assert.False(blurred.AsSpan(0, w * h * 4).SequenceEqual(source.AsSpan(0, w * h * 4)));
    }

    [Fact]
    public void GaussianBlur_LargerRadius_SpreadsImpulseMoreAndLowersPeak()
    {
        const int w = 65, h = 65;
        var source = new byte[w * h * 4];
        // 中心 9×9 白色方块（足够大以避免 8-bit 取整吞掉扩散响应）。
        for (int y = 28; y <= 36; y++)
        {
            for (int x = 28; x <= 36; x++)
            {
                int i = (y * w + x) * 4;
                source[i] = 255;
                source[i + 1] = 255;
                source[i + 2] = 255;
                source[i + 3] = 255;
            }
        }

        int center = (32 * w + 32) * 4;
        byte[] small = MosaicPixelator.GaussianBlur(source, w, h, w * 4, 6);
        byte[] large = MosaicPixelator.GaussianBlur(source, w, h, w * 4, 16);
        Assert.NotEqual(small, large);

        // 更大半径峰值更低、扩散更远。
        Assert.True(small[center] > 0);
        Assert.True(large[center] < small[center], $"center large={large[center]} small={small[center]}");
        int far = (32 * w + 44) * 4; // 距中心 12px（距方块边缘 8px）
        Assert.True(large[far] >= small[far], $"far large={large[far]} small={small[far]}");
        Assert.True(large[far] > 0, $"far large={large[far]}");

        // 全部像素 Alpha 固定 255。
        for (int i = 3; i < large.Length; i += 4)
        {
            Assert.Equal((byte)255, large[i]);
        }
    }

    [Fact]
    public void GaussianBlur_HandlesUniformColorAndStrideBounds()
    {
        const int w = 17, h = 9;
        var uniform = new byte[w * h * 4];
        for (int i = 0; i < uniform.Length; i += 4)
        {
            uniform[i] = 111;
            uniform[i + 1] = 122;
            uniform[i + 2] = 133;
            uniform[i + 3] = 0;
        }

        byte[] blurred = MosaicPixelator.GaussianBlur(uniform, w, h, w * 4, 6);
        for (int i = 0; i < blurred.Length; i += 4)
        {
            Assert.Equal((byte)111, blurred[i]);
            Assert.Equal((byte)122, blurred[i + 1]);
            Assert.Equal((byte)133, blurred[i + 2]);
            Assert.Equal((byte)255, blurred[i + 3]);
        }

        // stride > width*4 的输入也能正确读取
        var padded = new byte[w * 3 * h * 4];
        for (int y = 0; y < h; y++)
        {
            Buffer.BlockCopy(uniform, y * w * 4, padded, y * w * 3 * 4, w * 4);
        }

        byte[] paddedResult = MosaicPixelator.GaussianBlur(padded, w, h, w * 3 * 4, 6);
        Assert.Equal(blurred, paddedResult);
    }

    [Fact]
    public void GaussianBlur_RejectsInvalidArguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MosaicPixelator.GaussianBlur(new byte[10], 0, 1, 4, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => MosaicPixelator.GaussianBlur(new byte[10], 1, 0, 4, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => MosaicPixelator.GaussianBlur(new byte[10], 2, 2, 8, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MosaicPixelator.GaussianBlur(new byte[10], 4, 4, 8, 2));
        Assert.Throws<ArgumentException>(() => MosaicPixelator.GaussianBlur(new byte[2], 4, 4, 16, 2));
    }

    [Fact]
    public void Annotation_StyleAndSize_AreRecordedPreservedByEditingAndHistory()
    {
        var mosaic = new MosaicAnnotation(new[] { new PixelPoint(1, 1), new PixelPoint(5, 5) }, 16)
        {
            Style = MosaicStyle.GaussianBlur,
            Color = RgbColor.Blue,
            Width = StrokeWidthTier.Thick,
        };
        var region = new RegionMosaicAnnotation(new PixelPoint(0, 0), new PixelPoint(10, 10), 6)
        {
            Style = MosaicStyle.GaussianBlur,
        };

        Assert.Equal(MosaicStyle.GaussianBlur, mosaic.Style);
        Assert.Equal(16, mosaic.BlockSize);
        Assert.Equal(MosaicStyle.GaussianBlur, region.Style);
        Assert.Equal(6, region.BlockSize);

        Annotation movedMosaic = AnnotationEditing.Translate(mosaic, 7, -3);
        Annotation recolored = AnnotationEditing.Recolor(movedMosaic, RgbColor.Green);
        Annotation restyled = AnnotationEditing.Restyle(recolored, StrokeWidthTier.Thin);
        var typedMosaic = Assert.IsType<MosaicAnnotation>(restyled);
        Assert.Equal(MosaicStyle.GaussianBlur, typedMosaic.Style);
        Assert.Equal(16, typedMosaic.BlockSize);
        Assert.Equal(RgbColor.Green, typedMosaic.Color);
        Assert.Equal(StrokeWidthTier.Thin, typedMosaic.Width);

        Annotation movedRegion = AnnotationEditing.Translate(region, 4, 4);
        var typedRegion = Assert.IsType<RegionMosaicAnnotation>(movedRegion);
        Assert.Equal(MosaicStyle.GaussianBlur, typedRegion.Style);
        Assert.Equal(6, typedRegion.BlockSize);

        var history = new AnnotationHistory();
        history.Add(mosaic);
        history.Replace(0, AnnotationEditing.Translate(mosaic, 2, 2));
        var current = Assert.IsType<MosaicAnnotation>(history[0]);
        Assert.Equal(MosaicStyle.GaussianBlur, current.Style);
        Assert.Equal(16, current.BlockSize);
        history.Undo();
        var restored = Assert.IsType<MosaicAnnotation>(history[0]);
        Assert.Equal(MosaicStyle.GaussianBlur, restored.Style);
        Assert.Equal(16, restored.BlockSize);

        // 旧标注默认像素化 10
        var legacy = new MosaicAnnotation(new[] { new PixelPoint(0, 0), new PixelPoint(4, 4) });
        Assert.Equal(MosaicStyle.Pixelate, legacy.Style);
        Assert.Equal(10, legacy.BlockSize);
    }

    [Fact]
    public void ExportComposer_GaussianBlurRegion_MatchesBlurredSource_AndPreviewRendererAgrees()
    {
        StaRunner.Run(() =>
        {
            const int w = 80, h = 60;
            BitmapSource source = TestPixels.MakeSource(w, h, (x, y) =>
            {
                bool black = ((x / 3) + (y / 3)) % 2 == 0;
                return black ? ((byte)20, (byte)30, (byte)40) : ((byte)220, (byte)210, (byte)200);
            });
            byte[] sourceBgra = TestPixels.ReadBgra(source);
            byte[] blurredBytes = MosaicPixelator.GaussianBlur(sourceBgra, w, h, w * 4, 16);
            BitmapSource blurredBitmap = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, blurredBytes, w * 4);
            blurredBitmap.Freeze();
            int providerCalls = 0;
            Func<MosaicStyle, int, BitmapSource> mosaicProvider = (style, size) =>
            {
                providerCalls++;
                Assert.Equal(MosaicStyle.GaussianBlur, style);
                Assert.Equal(16, size);
                return blurredBitmap;
            };

            var selection = new PixelRect(0, 0, w, h);
            var region = new RegionMosaicAnnotation(new PixelPoint(15, 10), new PixelPoint(65, 45), 16)
            {
                Style = MosaicStyle.GaussianBlur,
            };
            BitmapSource exported = ExportComposer.Compose(
                source,
                new PixelRect(0, 0, w, h),
                selection,
                new Annotation[] { region },
                renderScale: 1.0,
                pixelatedBitmapProvider: null,
                polygonVertices: null,
                mosaicBitmapProvider: mosaicProvider);
            Assert.True(providerCalls >= 1);
            byte[] exportedPixels = TestPixels.ReadBgra(exported);

            // 选区内部（矩形马赛克范围）应与模糊后的原图同坐标像素一致；范围外保持原图。
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var actual = TestPixels.At(exportedPixels, w, x, y);
                    if (x >= 15 && x < 65 && y >= 10 && y < 45)
                    {
                        int i = (y * w + x) * 4;
                        Assert.Equal(blurredBytes[i], actual.B);
                        Assert.Equal(blurredBytes[i + 1], actual.G);
                        Assert.Equal(blurredBytes[i + 2], actual.R);
                    }
                    else
                    {
                        var expected = TestPixels.At(sourceBgra, w, x, y);
                        Assert.Equal(expected.B, actual.B);
                        Assert.Equal(expected.G, actual.G);
                        Assert.Equal(expected.R, actual.R);
                    }
                }
            }

            // 预览（AnnotationRenderer 同一 provider、同一坐标系）与导出逐像素一致。
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawImage(source, new Rect(0, 0, w, h));
                AnnotationRenderer.DrawOne(dc, region, 1.0, null, new PixelRect(0, 0, w, h), mosaicProvider);
            }

            var preview = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            preview.Render(visual);
            preview.Freeze();
            byte[] previewPixels = TestPixels.ReadBgra(preview);
            for (int i = 0; i < exportedPixels.Length; i += 4)
            {
                Assert.Equal(exportedPixels[i], previewPixels[i]);
                Assert.Equal(exportedPixels[i + 1], previewPixels[i + 1]);
                Assert.Equal(exportedPixels[i + 2], previewPixels[i + 2]);
            }
        });
    }

    [Fact]
    public void ExportComposer_PixelateAnnotation_WithStyleProvider_UsesBlockSize()
    {
        StaRunner.Run(() =>
        {
            const int w = 60, h = 40, size = 6;
            BitmapSource source = TestPixels.MakeSource(w, h, (x, y) =>
                ((x / 2 + y / 2) % 2 == 0) ? ((byte)10, (byte)20, (byte)30) : ((byte)230, (byte)220, (byte)210));
            byte[] sourceBgra = TestPixels.ReadBgra(source);
            byte[] pixelatedBytes = MosaicPixelator.Pixelate(sourceBgra, w, h, w * 4, size);
            BitmapSource pixelatedBitmap = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, pixelatedBytes, w * 4);
            pixelatedBitmap.Freeze();
            MosaicStyle? seenStyle = null;
            int? seenSize = null;
            Func<MosaicStyle, int, BitmapSource> provider = (style, blockSize) =>
            {
                seenStyle = style;
                seenSize = blockSize;
                return pixelatedBitmap;
            };

            var region = new RegionMosaicAnnotation(new PixelPoint(6, 6), new PixelPoint(42, 30), size)
            {
                Style = MosaicStyle.Pixelate,
            };
            BitmapSource exported = ExportComposer.Compose(
                source,
                new PixelRect(0, 0, w, h),
                new PixelRect(0, 0, w, h),
                new Annotation[] { region },
                1.0,
                pixelatedBitmapProvider: null,
                polygonVertices: null,
                mosaicBitmapProvider: provider);
            Assert.Equal(MosaicStyle.Pixelate, seenStyle);
            Assert.Equal(size, seenSize);
            byte[] pixels = TestPixels.ReadBgra(exported);
            for (int y = 6; y < 30; y++)
            {
                for (int x = 6; x < 42; x++)
                {
                    int i = (y * w + x) * 4;
                    var actual = TestPixels.At(pixels, w, x, y);
                    Assert.Equal(pixelatedBytes[i], actual.B);
                    Assert.Equal(pixelatedBytes[i + 1], actual.G);
                    Assert.Equal(pixelatedBytes[i + 2], actual.R);
                }
            }
        });
    }
}

public class V15AutoActionTests
{
    [Fact]
    public void RecursionGuards_PreventMutualTriggering()
    {
        // 保存成功：copyOnSave 开 → 复制；但由自动保存触发的保存不再复制。
        Assert.True(AutoActionPolicy.ShouldCopyAfterSave(copyOnSave: true, saveSucceeded: true));
        Assert.False(AutoActionPolicy.ShouldCopyAfterSave(copyOnSave: true, saveSucceeded: false));
        Assert.False(AutoActionPolicy.ShouldCopyAfterSave(copyOnSave: false, saveSucceeded: true));
        Assert.False(AutoActionPolicy.ShouldCopyAfterSave(copyOnSave: true, saveSucceeded: true, isAutoSave: true));

        // 复制成功：autoSaveOnCopy 开 → 自动保存；但由复制到剪贴板触发的复制不再自动保存。
        Assert.True(AutoActionPolicy.ShouldAutoSaveAfterCopy(autoSaveOnCopy: true, copySucceeded: true));
        Assert.False(AutoActionPolicy.ShouldAutoSaveAfterCopy(autoSaveOnCopy: true, copySucceeded: false));
        Assert.False(AutoActionPolicy.ShouldAutoSaveAfterCopy(autoSaveOnCopy: false, copySucceeded: true));
        Assert.False(AutoActionPolicy.ShouldAutoSaveAfterCopy(autoSaveOnCopy: true, copySucceeded: true, isCopyOnSave: true));

        // 两者同开：一次保存只多一次复制、一次复制只多一次保存，不会链式递归。
        bool copyAfterSave = AutoActionPolicy.ShouldCopyAfterSave(true, true);
        Assert.True(copyAfterSave);
        Assert.False(AutoActionPolicy.ShouldAutoSaveAfterCopy(true, copySucceeded: copyAfterSave, isCopyOnSave: true));
        bool autoSaveAfterCopy = AutoActionPolicy.ShouldAutoSaveAfterCopy(true, true);
        Assert.True(autoSaveAfterCopy);
        Assert.False(AutoActionPolicy.ShouldCopyAfterSave(true, saveSucceeded: autoSaveAfterCopy, isAutoSave: true));
    }

    [Fact]
    public void ResolveUniquePath_UsesOriginalThenAppendsSuffix()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v15-path-test");
        string first = AutoActionPolicy.ResolveUniquePath(dir, "截图_20261229_120000.png", _ => false);
        Assert.Equal(Path.Combine(dir, "截图_20261229_120000.png"), first);

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            first,
            Path.Combine(dir, "截图_20261229_120000_2.png"),
        };
        string third = AutoActionPolicy.ResolveUniquePath(dir, "截图_20261229_120000.png", existing.Contains);
        Assert.Equal(Path.Combine(dir, "截图_20261229_120000_3.png"), third);
        Assert.DoesNotContain(third, existing);

        // 不带扩展名时自动补 .png
        string noExt = AutoActionPolicy.ResolveUniquePath(dir, "shot", _ => false);
        Assert.Equal(Path.Combine(dir, "shot.png"), noExt);

        // 模板中已有 {seq} 仍可叠加 _2 后缀，绝不覆盖
        string seqName = CaptureNaming.FormatFileName(new DateTime(2026, 12, 29, 12, 0, 0), CaptureFileType.Screenshot, "{type}_{seq}", 7);
        Assert.Equal("截图_7.png", seqName);
        string seqSecond = AutoActionPolicy.ResolveUniquePath(dir, seqName, p => p.EndsWith("截图_7.png", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(Path.Combine(dir, "截图_7_2.png"), seqSecond);
    }

    [Fact]
    public void ResolveUniquePath_RealFiles_NeverOverwritesAndThrowsWhenExhausted()
    {
        string dir = Path.Combine(Path.GetTempPath(), "xhai-v15-path-real-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string original = Path.Combine(dir, "截图_20261229_120000.png");
            File.WriteAllText(original, "keep");
            string next = AutoActionPolicy.ResolveUniquePath(dir, "截图_20261229_120000.png");
            Assert.Equal(Path.Combine(dir, "截图_20261229_120000_2.png"), next);
            File.WriteAllText(next, "second");
            string third = AutoActionPolicy.ResolveUniquePath(dir, "截图_20261229_120000.png");
            Assert.Equal(Path.Combine(dir, "截图_20261229_120000_3.png"), third);
            Assert.Equal("keep", File.ReadAllText(original));
            Assert.Equal("second", File.ReadAllText(next));

            Assert.Throws<IOException>(() => AutoActionPolicy.ResolveUniquePath(dir, "x.png", _ => true));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch { }
        }
    }
}

public class V15HistoryStoreTests
{
    private static byte[] MakePng(int width, int height, byte marker = 0)
    {
        var png = new byte[40];
        byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        Array.Copy(signature, png, signature.Length);
        png[8] = 0; png[9] = 0; png[10] = 0; png[11] = 13;
        png[12] = (byte)'I'; png[13] = (byte)'H'; png[14] = (byte)'D'; png[15] = (byte)'R';
        png[16] = (byte)(width >> 24); png[17] = (byte)(width >> 16); png[18] = (byte)(width >> 8); png[19] = (byte)width;
        png[20] = (byte)(height >> 24); png[21] = (byte)(height >> 16); png[22] = (byte)(height >> 8); png[23] = (byte)height;
        png[24] = 8; png[25] = 6; png[26] = 0; png[27] = 0; png[28] = 0;
        png[39] = marker;
        return png;
    }

    private sealed class TempDir : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "xhai-v15-history-" + Guid.NewGuid().ToString("N"));
        public TempDir() => Directory.CreateDirectory(Path);
        public void Dispose()
        {
            try { Directory.Delete(Path, recursive: true); } catch { }
        }
    }

    [Fact]
    public void TryReadPngSize_ValidatesSignatureAndIhdr()
    {
        byte[] png = MakePng(1920, 1080);
        Assert.True(ScreenshotHistoryStore.TryReadPngSize(png, out int w, out int h));
        Assert.Equal(1920, w);
        Assert.Equal(1080, h);
        Assert.False(ScreenshotHistoryStore.TryReadPngSize(new byte[10], out _, out _));
        byte[] badSig = MakePng(10, 10);
        badSig[0] = 0;
        Assert.False(ScreenshotHistoryStore.TryReadPngSize(badSig, out _, out _));
        byte[] badChunk = MakePng(10, 10);
        badChunk[12] = (byte)'X';
        Assert.False(ScreenshotHistoryStore.TryReadPngSize(badChunk, out _, out _));
        byte[] zero = MakePng(0, 10);
        Assert.False(ScreenshotHistoryStore.TryReadPngSize(zero, out _, out _));
    }

    [Fact]
    public void Add_Enabled_PersistsPngAndMetadata_AndListReturns()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        var t = new DateTimeOffset(2026, 12, 29, 10, 20, 30, 456, TimeSpan.FromHours(8));
        HistoryAddResult result = store.Add(MakePng(320, 200, 7), HistorySource.LongCapture, t, enabled: true);
        Assert.True(result.Added);
        Assert.False(result.Disabled);
        Assert.Null(result.Error);
        HistoryEntry entry = Assert.IsType<HistoryEntry>(result.Entry);
        Assert.Equal(320, entry.Width);
        Assert.Equal(200, entry.Height);
        Assert.Equal(HistorySource.LongCapture, entry.Source);
        Assert.Equal(t, entry.Timestamp);
        Assert.True(store.TryGetPngPath(entry, out string path));
        Assert.True(File.Exists(path));
        Assert.Equal(MakePng(320, 200, 7), File.ReadAllBytes(path));
        Assert.True(File.Exists(store.IndexPath));

        IReadOnlyList<HistoryEntry> list = store.List();
        Assert.Single(list);
        Assert.Equal(entry, list[0]);
    }

    [Fact]
    public void Add_Disabled_DoesNotCreateAnything()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        HistoryAddResult result = store.Add(MakePng(10, 10), HistorySource.Screenshot, DateTimeOffset.Now, enabled: false);
        Assert.False(result.Added);
        Assert.True(result.Disabled);
        Assert.Null(result.Entry);
        Assert.Empty(store.List());
        Assert.False(Directory.Exists(dir.Path) && Directory.GetFiles(dir.Path).Length > 0);
    }

    [Fact]
    public void Add_InvalidPng_FailsWithoutFiles()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        HistoryAddResult bad = store.Add(new byte[] { 1, 2, 3 }, HistorySource.Screenshot, DateTimeOffset.Now, enabled: true);
        Assert.False(bad.Added);
        Assert.False(bad.Disabled);
        Assert.NotNull(bad.Error);
        Assert.Empty(store.List());
        HistoryAddResult nullPng = store.Add(null, HistorySource.Screenshot, DateTimeOffset.Now, enabled: true);
        Assert.False(nullPng.Added);
        Assert.NotNull(nullPng.Error);
    }

    [Fact]
    public void List_IsSortedByTimestampDescending()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        var baseTime = new DateTimeOffset(2026, 12, 29, 8, 0, 0, TimeSpan.FromHours(8));
        store.Add(MakePng(10, 10), HistorySource.Screenshot, baseTime, enabled: true);
        store.Add(MakePng(20, 10), HistorySource.Pin, baseTime.AddMinutes(5), enabled: true);
        store.Add(MakePng(30, 10), HistorySource.Fullscreen, baseTime.AddMinutes(2), enabled: true);
        store.Add(MakePng(40, 10), HistorySource.LongCapture, baseTime.AddMinutes(10), enabled: true);

        IReadOnlyList<HistoryEntry> list = store.List();
        Assert.Equal(new[] { 40, 20, 30, 10 }, list.Select(e => e.Width).ToArray());
        Assert.Equal(HistorySource.LongCapture, list[0].Source);
    }

    [Fact]
    public void Add_KeepsAtMost50_EvictsOldestAndDeletesFiles()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        var t0 = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        for (int i = 0; i < 52; i++)
        {
            HistoryAddResult r = store.Add(MakePng(10 + i, 20 + i, (byte)i), HistorySource.Screenshot, t0.AddSeconds(i), enabled: true);
            Assert.True(r.Added);
        }

        IReadOnlyList<HistoryEntry> list = store.List();
        Assert.Equal(50, list.Count);
        Assert.Equal(61, list[0].Width); // i=51 最新
        Assert.Equal(12, list[^1].Width); // i=2 为保留的最旧（i=0,1 被淘汰）
        Assert.Equal(50, Directory.GetFiles(dir.Path, "*.png").Length);
        Assert.DoesNotContain(list, e => e.Width == 10 || e.Width == 11);
        // 索引也仅含 50 条
        string index = File.ReadAllText(store.IndexPath);
        Assert.Equal(50, index.Split("\"file\"").Length - 1);
    }

    [Fact]
    public void Delete_RemovesEntryAndFile_ClearRemovesAll()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        var t = new DateTimeOffset(2026, 12, 29, 9, 0, 0, TimeSpan.Zero);
        HistoryEntry e1 = store.Add(MakePng(10, 10), HistorySource.Screenshot, t, true).Entry!;
        HistoryEntry e2 = store.Add(MakePng(20, 20), HistorySource.Pin, t.AddSeconds(1), true).Entry!;
        store.TryGetPngPath(e1, out string p1);
        store.TryGetPngPath(e2, out string p2);
        Assert.True(File.Exists(p1));
        Assert.True(File.Exists(p2));

        Assert.True(store.Delete(e2.Id));
        Assert.False(store.Delete("does-not-exist"));
        Assert.False(File.Exists(p2));
        Assert.True(File.Exists(p1));
        Assert.Single(store.List());
        Assert.Equal(e1.Id, store.List()[0].Id);

        // 放一个未登记的 PNG 也应被清空
        File.WriteAllBytes(Path.Combine(dir.Path, "untracked.png"), MakePng(5, 5));
        int removed = store.Clear();
        Assert.Equal(2, removed);
        Assert.Empty(store.List());
        Assert.Empty(Directory.GetFiles(dir.Path, "*.png"));
        Assert.True(File.Exists(store.IndexPath));
        Assert.Contains("\"entries\": []", File.ReadAllText(store.IndexPath));
    }

    [Fact]
    public void Load_CorruptIndex_RebuildsFromPngFiles()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        var t = new DateTimeOffset(2026, 12, 29, 11, 0, 0, TimeSpan.FromHours(8));
        HistoryEntry e1 = store.Add(MakePng(640, 480), HistorySource.Pin, t, true).Entry!;
        HistoryEntry e2 = store.Add(MakePng(1280, 720), HistorySource.LongCapture, t.AddMinutes(1), true).Entry!;
        File.WriteAllText(store.IndexPath, "{ this is not valid json");

        HistoryLoadResult load = store.Load();
        Assert.True(load.IndexCorrupt);
        Assert.True(load.Rebuilt);
        Assert.Equal(2, load.Entries.Count);
        Assert.Equal(e2.Width, load.Entries[0].Width);
        Assert.Equal(e2.Height, load.Entries[0].Height);
        Assert.Equal(HistorySource.LongCapture, load.Entries[0].Source);
        Assert.Equal(HistorySource.Pin, load.Entries[1].Source);
        Assert.Equal(640, load.Entries[1].Width);

        // 索引已重建为合法 JSON，且后续加载不再报损坏
        HistoryLoadResult second = store.Load();
        Assert.False(second.IndexCorrupt);
        Assert.False(second.Rebuilt);
        Assert.Equal(2, second.Entries.Count);
        Assert.Equal(0, load.Entries.Count(e => e.Id == e1.Id && e.Width != 640));
    }

    [Fact]
    public void Load_MissingIndexWithPngFiles_Rebuilds()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        DateTimeOffset t = new(2026, 12, 29, 12, 0, 0, TimeSpan.FromHours(8));
        HistoryEntry e = store.Add(MakePng(800, 600), HistorySource.Fullscreen, t, true).Entry!;
        store.TryGetPngPath(e, out string pngPath);
        File.Delete(store.IndexPath);

        HistoryLoadResult load = store.Load();
        Assert.False(load.IndexCorrupt);
        Assert.True(load.Rebuilt);
        HistoryEntry rebuilt = Assert.Single(load.Entries);
        Assert.Equal(800, rebuilt.Width);
        Assert.Equal(600, rebuilt.Height);
        Assert.Equal(HistorySource.Fullscreen, rebuilt.Source);
        Assert.True(File.Exists(pngPath));
        Assert.True(File.Exists(store.IndexPath));
    }

    [Fact]
    public void Load_InvalidEntriesInIndex_AreIgnoredAndIndexRepaired()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        DateTimeOffset t = new(2026, 12, 29, 13, 0, 0, TimeSpan.Zero);
        HistoryEntry valid = store.Add(MakePng(320, 240), HistorySource.Screenshot, t, true).Entry!;
        string missingFile = "missing_20261229_130000_000_screenshot_deadbeef.png";
        string badPath = "../evil.png";
        File.WriteAllBytes(Path.Combine(dir.Path, "corrupt.png"), new byte[] { 1, 2, 3, 4 });
        string json = $$"""
        {
          "version": 1,
          "entries": [
            { "id": "{{valid.Id}}", "file": "{{valid.FileName}}", "timestamp": "2026-12-29T13:00:00.0000000+00:00", "width": 320, "height": 240, "source": "screenshot" },
            { "id": "m1", "file": "{{missingFile}}", "timestamp": "2026-12-29T13:01:00Z", "width": 10, "height": 10, "source": "pin" },
            { "id": "m2", "file": "{{badPath}}", "timestamp": "2026-12-29T13:01:00Z", "width": 10, "height": 10, "source": "pin" },
            { "id": "m3", "file": "corrupt.png", "timestamp": "2026-12-29T13:01:00Z", "width": 10, "height": 10, "source": "pin" },
            { "id": "m4", "file": "{{valid.FileName}}", "timestamp": "bad-date", "width": 10, "height": 10, "source": "pin" },
            { "id": "m5", "file": "{{valid.FileName}}", "timestamp": "2026-12-29T13:01:00Z", "width": 10, "height": 10, "source": "bogus" },
            { "id": "m6", "file": "{{valid.FileName}}", "timestamp": "2026-12-29T13:01:00Z", "width": 0, "height": 10, "source": "pin" },
            "not-an-object"
          ]
        }
        """;
        File.WriteAllText(store.IndexPath, json);

        HistoryLoadResult load = store.Load();
        Assert.Single(load.Entries);
        Assert.Equal(valid.Id, load.Entries[0].Id);
        Assert.True(load.Warnings.Count >= 5);
        Assert.False(load.IndexCorrupt);
        // 修复后的索引不再含损坏条目
        string repaired = File.ReadAllText(store.IndexPath);
        Assert.DoesNotContain("m1", repaired);
        Assert.DoesNotContain("evil.png", repaired);
        Assert.True(store.Load().Entries.Count == 1);
    }

    [Fact]
    public void TryGetPngPath_RejectsUnsafeNames()
    {
        using var dir = new TempDir();
        var store = new ScreenshotHistoryStore(dir.Path);
        Assert.False(store.TryGetPngPath(new HistoryEntry("a", "../evil.png", DateTimeOffset.Now, 1, 1, HistorySource.Screenshot), out _));
        Assert.False(store.TryGetPngPath(new HistoryEntry("b", "sub/evil.png", DateTimeOffset.Now, 1, 1, HistorySource.Screenshot), out _));
        Assert.True(store.TryGetPngPath(new HistoryEntry("c", "ok.png", DateTimeOffset.Now, 1, 1, HistorySource.Screenshot), out string path));
        Assert.Equal(Path.Combine(dir.Path, "ok.png"), path);
    }

    [Fact]
    public void Store_DefaultMaxEntries_Is50_AndInvalidArgumentsThrow()
    {
        Assert.Equal(50, ScreenshotHistoryStore.DefaultMaxEntries);
        using var dir = new TempDir();
        Assert.Equal(50, new ScreenshotHistoryStore(dir.Path).MaxEntries);
        Assert.Throws<ArgumentException>(() => new ScreenshotHistoryStore(" "));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScreenshotHistoryStore(dir.Path, 0));
    }

    [Fact]
    public void HistorySources_RoundTripAllValues()
    {
        foreach (HistorySource source in Enum.GetValues<HistorySource>())
        {
            string value = HistorySources.ToSettingsValue(source);
            Assert.True(HistorySources.TryParse(value, out HistorySource parsed));
            Assert.Equal(source, parsed);
        }

        Assert.False(HistorySources.TryParse("nope", out HistorySource fallback));
        Assert.Equal(HistorySource.Screenshot, fallback);
    }
}
