using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Selection;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

public class V16SettingsTests
{
    [Fact]
    public void Defaults_ForV16Fields_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;
        Assert.Equal(TextSize.Medium, d.TextSize);
        Assert.Equal(TextBackground.None, d.TextBackground);
        Assert.False(d.WatermarkEnabled);
        Assert.Equal("便捷截屏小工具", d.WatermarkText);
        Assert.Equal(WatermarkPosition.BottomRight, d.WatermarkPosition);
        Assert.Equal(WatermarkOpacity.Medium, d.WatermarkOpacity);
        Assert.Equal("Ctrl+Alt+F", d.FixedRegionHotkey);
        Assert.Null(d.FixedRegion);
        Assert.Equal("Ctrl+Alt+F", AppSettings.DefaultFixedRegionHotkey);
        Assert.Equal(18.0, TextStyles.GetFontDip(TextSize.Small));
        Assert.Equal(24.0, TextStyles.GetFontDip(TextSize.Medium));
        Assert.Equal(32.0, TextStyles.GetFontDip(TextSize.Large));
    }

    [Fact]
    public void Parse_V015LegacyFile_DefaultsNewFieldsWithoutWarnings()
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
          "hidePinsOnCapture": false,
          "historyEnabled": true,
          "copyOnSave": false,
          "autoSaveOnCopy": false,
          "mosaicStyle": "pixelate",
          "mosaicSize": "medium"
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);
        Assert.Empty(result.Warnings);
        Assert.Equal(TextSize.Medium, result.Settings.TextSize);
        Assert.Equal(TextBackground.None, result.Settings.TextBackground);
        Assert.False(result.Settings.WatermarkEnabled);
        Assert.Equal("便捷截屏小工具", result.Settings.WatermarkText);
        Assert.Equal(WatermarkPosition.BottomRight, result.Settings.WatermarkPosition);
        Assert.Equal(WatermarkOpacity.Medium, result.Settings.WatermarkOpacity);
        Assert.Equal("Ctrl+Alt+F", result.Settings.FixedRegionHotkey);
        Assert.Null(result.Settings.FixedRegion);
    }

    [Theory]
    [InlineData("small", TextSize.Small)]
    [InlineData("SMALL", TextSize.Small)]
    [InlineData("medium", TextSize.Medium)]
    [InlineData("large", TextSize.Large)]
    [InlineData("Large", TextSize.Large)]
    public void Parse_TextSize_Valid(string raw, TextSize expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "textSize": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.TextSize);
    }

    [Theory]
    [InlineData("\"huge\"")]
    [InlineData("24")]
    [InlineData("null")]
    [InlineData("true")]
    public void Parse_TextSize_InvalidFallsBackMediumWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "textSize": {{raw}} }""");
        Assert.Equal(TextSize.Medium, result.Settings.TextSize);
        Assert.Contains(result.Warnings, w => w.Contains("textSize", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("none", TextBackground.None)]
    [InlineData("white", TextBackground.White)]
    [InlineData("BLACK", TextBackground.Black)]
    public void Parse_TextBackground_Valid(string raw, TextBackground expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "textBackground": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.TextBackground);
    }

    [Theory]
    [InlineData("\"yellow\"")]
    [InlineData("1")]
    [InlineData("null")]
    public void Parse_TextBackground_InvalidFallsBackNoneWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "textBackground": {{raw}} }""");
        Assert.Equal(TextBackground.None, result.Settings.TextBackground);
        Assert.Contains(result.Warnings, w => w.Contains("textBackground", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("true", true, false)]
    [InlineData("false", false, false)]
    [InlineData("1", false, true)]
    [InlineData("\"true\"", false, true)]
    [InlineData("null", false, true)]
    public void Parse_WatermarkEnabled_BooleanOrDefaultWithWarning(string raw, bool expected, bool expectWarning)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "watermarkEnabled": {{raw}} }""");
        Assert.Equal(expected, result.Settings.WatermarkEnabled);
        Assert.Equal(expectWarning, result.Warnings.Any(w => w.Contains("watermarkEnabled", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("\"内部资料\"", "内部资料")]
    [InlineData("\"  内部资料  \"", "内部资料")]
    [InlineData("\"\"", "")]
    public void Parse_WatermarkText_ValidTrims(string raw, string expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "watermarkText": {{raw}} }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.WatermarkText);
    }

    [Fact]
    public void Parse_WatermarkText_TooLongOrControlOrWrongTypeFallsBackDefaultWithWarning()
    {
        string tooLong = new('水', AppSettings.MaxWatermarkTextLength + 1);
        foreach (string json in new[]
        {
            $$"""{ "watermarkText": "{{tooLong}}" }""",
            """{ "watermarkText": "第一行\n第二行" }""",
            """{ "watermarkText": 123 }""",
            """{ "watermarkText": null }""",
        })
        {
            SettingsParseResult result = SettingsCodec.Parse(json);
            Assert.Equal("便捷截屏小工具", result.Settings.WatermarkText);
            Assert.Contains(result.Warnings, w => w.Contains("watermarkText", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("bottom-right", WatermarkPosition.BottomRight)]
    [InlineData("bottom-left", WatermarkPosition.BottomLeft)]
    [InlineData("top-right", WatermarkPosition.TopRight)]
    [InlineData("top-left", WatermarkPosition.TopLeft)]
    [InlineData("TILE", WatermarkPosition.Tile)]
    public void Parse_WatermarkPosition_Valid(string raw, WatermarkPosition expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "watermarkPosition": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.WatermarkPosition);
    }

    [Theory]
    [InlineData("\"center\"")]
    [InlineData("0")]
    [InlineData("null")]
    public void Parse_WatermarkPosition_InvalidFallsBackBottomRightWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "watermarkPosition": {{raw}} }""");
        Assert.Equal(WatermarkPosition.BottomRight, result.Settings.WatermarkPosition);
        Assert.Contains(result.Warnings, w => w.Contains("watermarkPosition", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("light", WatermarkOpacity.Light)]
    [InlineData("medium", WatermarkOpacity.Medium)]
    [InlineData("DARK", WatermarkOpacity.Dark)]
    public void Parse_WatermarkOpacity_Valid(string raw, WatermarkOpacity expected)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "watermarkOpacity": "{{raw}}" }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(expected, result.Settings.WatermarkOpacity);
    }

    [Theory]
    [InlineData("\"solid\"")]
    [InlineData("45")]
    [InlineData("null")]
    public void Parse_WatermarkOpacity_InvalidFallsBackMediumWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "watermarkOpacity": {{raw}} }""");
        Assert.Equal(WatermarkOpacity.Medium, result.Settings.WatermarkOpacity);
        Assert.Contains(result.Warnings, w => w.Contains("watermarkOpacity", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_FixedRegionHotkey_ValidEmptyAndInvalid()
    {
        SettingsParseResult normalized = SettingsCodec.Parse("""{ "fixedRegionHotkey": "ctrl + alt + f" }""");
        Assert.Empty(normalized.Warnings);
        Assert.Equal("Ctrl+Alt+F", normalized.Settings.FixedRegionHotkey);

        SettingsParseResult disabled = SettingsCodec.Parse("""{ "fixedRegionHotkey": "" }""");
        Assert.Empty(disabled.Warnings);
        Assert.Equal(string.Empty, disabled.Settings.FixedRegionHotkey);

        SettingsParseResult spaces = SettingsCodec.Parse("""{ "fixedRegionHotkey": "   " }""");
        Assert.Empty(spaces.Warnings);
        Assert.Equal(string.Empty, spaces.Settings.FixedRegionHotkey);

        foreach (string json in new[]
        {
            """{ "fixedRegionHotkey": "Ctrl+" }""",
            """{ "fixedRegionHotkey": "Ctrl+Alt" }""",
            """{ "fixedRegionHotkey": 123 }""",
            """{ "fixedRegionHotkey": null }""",
            """{ "fixedRegionHotkey": true }""",
        })
        {
            SettingsParseResult result = SettingsCodec.Parse(json);
            Assert.Equal("Ctrl+Alt+F", result.Settings.FixedRegionHotkey);
            Assert.Contains(result.Warnings, w => w.Contains("fixedRegionHotkey", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Parse_FixedRegion_ValidNullAndInvalid()
    {
        SettingsParseResult valid = SettingsCodec.Parse("""{ "fixedRegion": { "x": 100, "y": -50, "width": 640, "height": 480 } }""");
        Assert.Empty(valid.Warnings);
        Assert.Equal(new PixelRect(100, -50, 640, 480), valid.Settings.FixedRegion);

        SettingsParseResult nullRegion = SettingsCodec.Parse("""{ "fixedRegion": null }""");
        Assert.Empty(nullRegion.Warnings);
        Assert.Null(nullRegion.Settings.FixedRegion);

        foreach (string json in new[]
        {
            """{ "fixedRegion": { "x": 0, "y": 0, "width": 0, "height": 100 } }""",
            """{ "fixedRegion": { "x": 0, "y": 0, "width": 100, "height": -1 } }""",
            """{ "fixedRegion": { "x": 0, "y": 0, "width": 100 } }""",
            """{ "fixedRegion": { "x": 1.5, "y": 0, "width": 100, "height": 100 } }""",
            """{ "fixedRegion": "100,100,200,200" }""",
            """{ "fixedRegion": { "x": 2000000, "y": 0, "width": 100, "height": 100 } }""",
        })
        {
            SettingsParseResult result = SettingsCodec.Parse(json);
            Assert.Null(result.Settings.FixedRegion);
            Assert.Contains(result.Warnings, w => w.Contains("fixedRegion", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Serialize_AndParse_RoundTripsAllV16Fields()
    {
        var settings = new AppSettings
        {
            TextSize = TextSize.Large,
            TextBackground = TextBackground.Black,
            WatermarkEnabled = true,
            WatermarkText = "内部资料",
            WatermarkPosition = WatermarkPosition.Tile,
            WatermarkOpacity = WatermarkOpacity.Dark,
            FixedRegionHotkey = "Ctrl+Shift+F8",
            FixedRegion = new PixelRect(120, 80, 800, 600),
        };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"textSize\": \"large\"", json);
        Assert.Contains("\"textBackground\": \"black\"", json);
        Assert.Contains("\"watermarkEnabled\": true", json);
        Assert.Contains("\"watermarkText\": \"内部资料\"", json);
        Assert.Contains("\"watermarkPosition\": \"tile\"", json);
        Assert.Contains("\"watermarkOpacity\": \"dark\"", json);
        Assert.Contains("\"fixedRegionHotkey\": \"Ctrl+Shift+F8\"", json);
        Assert.Contains("\"fixedRegion\": {", json);

        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(TextSize.Large, parsed.Settings.TextSize);
        Assert.Equal(TextBackground.Black, parsed.Settings.TextBackground);
        Assert.True(parsed.Settings.WatermarkEnabled);
        Assert.Equal("内部资料", parsed.Settings.WatermarkText);
        Assert.Equal(WatermarkPosition.Tile, parsed.Settings.WatermarkPosition);
        Assert.Equal(WatermarkOpacity.Dark, parsed.Settings.WatermarkOpacity);
        Assert.Equal("Ctrl+Shift+F8", parsed.Settings.FixedRegionHotkey);
        Assert.Equal(new PixelRect(120, 80, 800, 600), parsed.Settings.FixedRegion);
    }

    [Fact]
    public void Serialize_DisabledFixedRegionHotkeyAndUnsetRegion_RoundTrips()
    {
        var settings = new AppSettings { FixedRegionHotkey = "   ", FixedRegion = null };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"fixedRegionHotkey\": \"\"", json);
        Assert.Contains("\"fixedRegion\": null", json);

        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(string.Empty, parsed.Settings.FixedRegionHotkey);
        Assert.Null(parsed.Settings.FixedRegion);
    }

    [Fact]
    public void Serialize_InvalidValuesAreNormalizedToDefaults()
    {
        var settings = new AppSettings
        {
            WatermarkText = new string('a', AppSettings.MaxWatermarkTextLength + 5),
            FixedRegionHotkey = "Ctrl+",
            FixedRegion = new PixelRect(0, 0, 0, 100),
        };
        string json = SettingsCodec.Serialize(settings);
        Assert.Contains("\"watermarkText\": \"便捷截屏小工具\"", json);
        Assert.Contains("\"fixedRegionHotkey\": \"Ctrl+Alt+F\"", json);
        Assert.Contains("\"fixedRegion\": null", json);
    }
}

public class V16TextAnnotationTests
{
    [Fact]
    public void TextAnnotation_Defaults_Are24DipAndNoBackground()
    {
        var annotation = new TextAnnotation(new PixelPoint(10, 20), "你好");
        Assert.Equal(24.0, annotation.FontSizeDip);
        Assert.Equal(TextBackground.None, annotation.Background);
        Assert.Equal(ToolKind.Text, annotation.Tool);
    }

    [Fact]
    public void TranslateRecolorWithText_PreserveFontSizeAndBackground()
    {
        var origin = new TextAnnotation(new PixelPoint(10, 20), "第一行\n第二行")
        {
            FontSizeDip = 32,
            Background = TextBackground.White,
            Color = RgbColor.Red,
            Width = StrokeWidthTier.Thick,
        };
        var moved = (TextAnnotation)AnnotationEditing.Translate(origin, 15, -5);
        Assert.Equal(32.0, moved.FontSizeDip);
        Assert.Equal(TextBackground.White, moved.Background);
        Assert.Equal(new PixelPoint(25, 15), moved.Position);

        var recolored = (TextAnnotation)AnnotationEditing.Recolor(moved, RgbColor.Blue);
        Assert.Equal(32.0, recolored.FontSizeDip);
        Assert.Equal(TextBackground.White, recolored.Background);

        TextAnnotation edited = AnnotationEditing.WithText(recolored, "新第一行\n新第二行\n第三行");
        Assert.Equal(32.0, edited.FontSizeDip);
        Assert.Equal(TextBackground.White, edited.Background);
        Assert.Equal(RgbColor.Blue, edited.Color);
        Assert.Contains("\n第三行", edited.Text);
    }

    [Fact]
    public void Bounds_GrowWithMultilineAndFontSizeAndBackgroundPadding()
    {
        var single = new TextAnnotation(new PixelPoint(100, 100), "测试文字");
        var twoLines = new TextAnnotation(new PixelPoint(100, 100), "测试文字\n第二行") { FontSizeDip = single.FontSizeDip };
        var largeTwoLines = new TextAnnotation(new PixelPoint(100, 100), "测试文字\n第二行") { FontSizeDip = 32 };
        var whiteBackground = new TextAnnotation(new PixelPoint(100, 100), "测试文字\n第二行")
        {
            FontSizeDip = 24,
            Background = TextBackground.White,
        };

        PixelRect one = AnnotationEditing.GetBounds(single, 1.0);
        PixelRect two = AnnotationEditing.GetBounds(twoLines, 1.0);
        PixelRect large = AnnotationEditing.GetBounds(largeTwoLines, 1.0);
        PixelRect withBackground = AnnotationEditing.GetBounds(whiteBackground, 1.0);

        Assert.True(two.Height > one.Height + 15);
        Assert.True(large.Height > two.Height + 10);
        Assert.True(large.Width > two.Width);
        Assert.True(withBackground.Width >= two.Width + 16);
        Assert.True(withBackground.Height >= two.Height + 8);

        // 命中：第二行区域与底色内边距都应命中；第一行上方远处不命中。
        var pointSecondLine = new PixelPoint(110, two.Top + (int)((two.Bottom - two.Top) * 0.72));
        Assert.True(AnnotationEditing.HitTestAnnotation(twoLines, pointSecondLine, 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(whiteBackground, new PixelPoint(94, 94), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(twoLines, new PixelPoint(100, 40), 1.0));
    }

    [Fact]
    public void Bounds_ScaleWithRenderScaleAndFontDip()
    {
        var annotation = new TextAnnotation(new PixelPoint(50, 50), "A\nB") { FontSizeDip = 32 };
        PixelRect scale1 = AnnotationEditing.GetBounds(annotation, 1.0);
        PixelRect scale15 = AnnotationEditing.GetBounds(annotation, 1.5);
        int height1 = scale1.Height;
        int height15 = scale15.Height;
        Assert.InRange((double)height15 / height1, 1.35, 1.65);
    }

    [Fact]
    public void AnnotationHistory_AddRange_IsSingleUndoStep_AndRedoRestoresAll()
    {
        var history = new AnnotationHistory();
        history.Add(new RectangleAnnotation(new PixelPoint(0, 0), new PixelPoint(10, 10)));
        var added = new Annotation[]
        {
            new RegionMosaicAnnotation(new PixelPoint(20, 20), new PixelPoint(80, 40)),
            new RegionMosaicAnnotation(new PixelPoint(100, 20), new PixelPoint(160, 40)),
            new RegionMosaicAnnotation(new PixelPoint(200, 20), new PixelPoint(260, 40)),
        };
        history.AddRange(added);

        Assert.Equal(4, history.AppliedCount);
        Assert.Equal(2, history.UndoCount);
        Assert.Equal(0, history.RedoCount);

        Assert.True(history.Undo());
        Assert.Equal(1, history.AppliedCount);
        Assert.Equal(1, history.UndoCount);
        Assert.Equal(1, history.RedoCount);

        Assert.True(history.Redo());
        Assert.Equal(4, history.AppliedCount);
        Assert.Equal(2, history.UndoCount);
        Assert.Equal(0, history.RedoCount);
    }

    [Fact]
    public void AnnotationHistory_AddRange_EmptyIsNoOp()
    {
        var history = new AnnotationHistory();
        history.AddRange(Array.Empty<Annotation>());
        Assert.Equal(0, history.AppliedCount);
        Assert.Equal(0, history.UndoCount);
        Assert.False(history.Undo());
    }

    [Fact]
    public void Render_MultilineWhiteAndBlackBackground_ProducesExpectedPixels()
    {
        StaRunner.Run(() =>
        {
            const int w = 240, h = 180;
            BitmapSource darkSource = TestPixels.MakeSource(w, h, (_, _) => (20, 20, 20));
            var whiteBg = new TextAnnotation(new PixelPoint(10, 10), "第一行\n第二行")
            {
                FontSizeDip = 24,
                Background = TextBackground.White,
            };
            BitmapSource outputWhite = ExportComposer.Compose(darkSource, new PixelRect(0, 0, w, h), new PixelRect(0, 0, w, h), new Annotation[] { whiteBg }, 1.0);
            byte[] bytesWhite = TestPixels.ReadBgra(outputWhite);

            // 圆角底色区域：位置(10,10) 内部像素应为半透明浅色叠加暗背景后的亮色。
            var corner = TestPixels.At(bytesWhite, w, 14, 14);
            Assert.True(corner.R > 160 && corner.G > 160 && corner.B > 160);
            var outside = TestPixels.At(bytesWhite, w, 4, 4);
            Assert.Equal(20, outside.R);

            // 第二行（行高 24*1.35=32.4，内边距 6，第二行起于 y≈48）应有文字像素（非纯底色）。
            int secondLineDarkPixels = 0;
            int secondLineLightPixels = 0;
            for (int y = 48; y < 78; y++)
            {
                for (int x = 20; x < 150; x++)
                {
                    var p = TestPixels.At(bytesWhite, w, x, y);
                    if (p.R < 120 && p.G < 120) secondLineDarkPixels++;
                    if (p.R > 200 && p.G > 200 && p.B > 200) secondLineLightPixels++;
                }
            }

            Assert.True(secondLineDarkPixels > 5, $"expected dark ink pixels on second line, got {secondLineDarkPixels}");
            Assert.True(secondLineLightPixels > 100);

            BitmapSource whiteSource = TestPixels.MakeWhite(w, h);
            var blackBg = new TextAnnotation(new PixelPoint(10, 10), "第一行\n第二行")
            {
                FontSizeDip = 24,
                Background = TextBackground.Black,
            };
            BitmapSource outputBlack = ExportComposer.Compose(whiteSource, new PixelRect(0, 0, w, h), new PixelRect(0, 0, w, h), new Annotation[] { blackBg }, 1.0);
            byte[] bytesBlack = TestPixels.ReadBgra(outputBlack);
            var blackCorner = TestPixels.At(bytesBlack, w, 14, 14);
            Assert.True(blackCorner.R < 150 && blackCorner.G < 150 && blackCorner.B < 150);

            // 黑底白字：文字内部存在接近纯白像素。
            int whiteInk = TestPixels.CountPixels(bytesBlack, w, h, (x, y, r, g, b) => x >= 15 && x < 200 && y >= 10 && y < 100 && r > 235 && g > 235 && b > 235);
            Assert.True(whiteInk > 10);
        });
    }

    [Fact]
    public void Render_FontSizeChangesVisualSize_AndNoBackgroundUsesTextColor()
    {
        StaRunner.Run(() =>
        {
            const int w = 260, h = 140;
            BitmapSource white = TestPixels.MakeWhite(w, h);
            var selection = new PixelRect(0, 0, w, h);
            var small = new TextAnnotation(new PixelPoint(10, 20), "字号") { FontSizeDip = TextStyles.SmallFontDip, Color = RgbColor.Red };
            var large = new TextAnnotation(new PixelPoint(10, 20), "字号") { FontSizeDip = TextStyles.LargeFontDip, Color = RgbColor.Red };

            BitmapSource smallOut = ExportComposer.Compose(white, selection, selection, new Annotation[] { small }, 1.0);
            BitmapSource largeOut = ExportComposer.Compose(white, selection, selection, new Annotation[] { large }, 1.0);
            byte[] smallBytes = TestPixels.ReadBgra(smallOut);
            byte[] largeBytes = TestPixels.ReadBgra(largeOut);

            int smallRed = TestPixels.CountPixels(smallBytes, w, h, (_, _, r, g, b) => r > 180 && g < 120 && b < 120);
            int largeRed = TestPixels.CountPixels(largeBytes, w, h, (_, _, r, g, b) => r > 180 && g < 120 && b < 120);
            Assert.True(smallRed > 10);
            Assert.True(largeRed > smallRed * 1.4, $"small={smallRed}, large={largeRed}");
        });
    }
}

public class V16WatermarkTests
{
    [Theory]
    [InlineData(100, 100, 14, 16)]
    [InlineData(640, 480, 14, 16)]
    [InlineData(800, 600, 18, 16)]
    [InlineData(2560, 1440, 43, 17)]
    [InlineData(4000, 3000, 72, 24)]
    public void Layout_FontSizeAndMargin_MatchClampFormula(int width, int height, double expectedFont, double expectedMargin)
    {
        Assert.Equal(expectedFont, WatermarkLayout.GetFontSizePx(width, height), 6);
        Assert.Equal(expectedMargin, WatermarkLayout.GetMarginPx(width, height), 6);
        Assert.InRange(WatermarkLayout.GetFontSizePx(width, height), WatermarkLayout.MinFontSizePx, WatermarkLayout.MaxFontSizePx);
        Assert.InRange(WatermarkLayout.GetMarginPx(width, height), WatermarkLayout.MinMarginPx, WatermarkLayout.MaxMarginPx);
    }

    [Fact]
    public void Layout_OpacitiesAndCornerOrigins()
    {
        Assert.Equal(0.25, WatermarkLayout.GetOpacityFactor(WatermarkOpacity.Light), 6);
        Assert.Equal(0.45, WatermarkLayout.GetOpacityFactor(WatermarkOpacity.Medium), 6);
        Assert.Equal(0.65, WatermarkLayout.GetOpacityFactor(WatermarkOpacity.Dark), 6);

        double margin = 20;
        Assert.Equal((980 - 20 - 100, 580 - 20 - 30), WatermarkLayout.GetCornerOrigin(WatermarkPosition.BottomRight, 980, 580, 100, 30, margin));
        Assert.Equal((20, 580 - 20 - 30), WatermarkLayout.GetCornerOrigin(WatermarkPosition.BottomLeft, 980, 580, 100, 30, margin));
        Assert.Equal((980 - 20 - 100, 20), WatermarkLayout.GetCornerOrigin(WatermarkPosition.TopRight, 980, 580, 100, 30, margin));
        Assert.Equal((20, 20), WatermarkLayout.GetCornerOrigin(WatermarkPosition.TopLeft, 980, 580, 100, 30, margin));
        Assert.Equal((0, 0), WatermarkLayout.GetCornerOrigin(WatermarkPosition.Tile, 980, 580, 100, 30, margin));
    }

    [Fact]
    public void Layout_TileStep_AndSettingsValues()
    {
        (double stepX, double stepY) = WatermarkLayout.GetTileStep(100, 20);
        Assert.Equal(140, stepX, 6);
        Assert.Equal(64, stepY, 6);
        Assert.Equal(-30, WatermarkLayout.TileRotationDegrees, 6);

        Assert.Equal("bottom-right", WatermarkLayout.ToSettingsValue(WatermarkPosition.BottomRight));
        Assert.Equal("tile", WatermarkLayout.ToSettingsValue(WatermarkPosition.Tile));
        Assert.Equal("light", WatermarkLayout.ToSettingsValue(WatermarkOpacity.Light));
        Assert.Equal("dark", WatermarkLayout.ToSettingsValue(WatermarkOpacity.Dark));
        Assert.True(WatermarkLayout.TryParsePosition("TOP-LEFT", out WatermarkPosition tl) && tl == WatermarkPosition.TopLeft);
        Assert.False(WatermarkLayout.TryParsePosition("center", out _));
        Assert.True(WatermarkLayout.TryParseOpacity("MEDIUM", out WatermarkOpacity mo) && mo == WatermarkOpacity.Medium);
        Assert.False(WatermarkLayout.TryParseOpacity("opaque", out _));
    }

    [Fact]
    public void Options_FromSettings_NullWhenDisabledOrEmpty()
    {
        Assert.Null(WatermarkOptions.FromSettings(new AppSettings { WatermarkEnabled = false, WatermarkText = "x" }));
        Assert.Null(WatermarkOptions.FromSettings(new AppSettings { WatermarkEnabled = true, WatermarkText = "   " }));
        WatermarkOptions? options = WatermarkOptions.FromSettings(new AppSettings
        {
            WatermarkEnabled = true,
            WatermarkText = "  内部  ",
            WatermarkPosition = WatermarkPosition.Tile,
            WatermarkOpacity = WatermarkOpacity.Dark,
        });
        Assert.NotNull(options);
        Assert.Equal("内部", options!.Text);
        Assert.Equal(WatermarkPosition.Tile, options.Position);
        Assert.Equal(WatermarkOpacity.Dark, options.Opacity);
    }

    [Fact]
    public void Apply_DisabledOrEmpty_ReturnsSameBitmapWithoutCopy()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(120, 80);
            Assert.Same(source, WatermarkRenderer.Apply(source, null));
            Assert.Same(source, WatermarkRenderer.Apply(source, new WatermarkOptions("   ", WatermarkPosition.BottomRight, WatermarkOpacity.Medium)));
        });
    }

    [Theory]
    [InlineData(WatermarkPosition.BottomRight, false, false)]
    [InlineData(WatermarkPosition.BottomLeft, false, true)]
    [InlineData(WatermarkPosition.TopRight, true, false)]
    [InlineData(WatermarkPosition.TopLeft, true, true)]
    public void Apply_CornerPositions_PlacePixelsInExpectedCornerOnly(
        WatermarkPosition position, bool top, bool left)
    {
        // 说明：top=true 表示像素出现在上半区；left=true 表示出现在左半区。
        StaRunner.Run(() =>
        {
            const int w = 640, h = 480;
            BitmapSource source = TestPixels.MakeWhite(w, h);
            var options = new WatermarkOptions("测试水印", position, WatermarkOpacity.Medium);
            BitmapSource result = WatermarkRenderer.Apply(source, options);
            Assert.Equal(w, result.PixelWidth);
            Assert.Equal(h, result.PixelHeight);
            Assert.Equal(96, result.DpiX, 6);
            byte[] bgra = TestPixels.ReadBgra(result);

            int topLeft = CountWatermarkPixels(bgra, w, 0, 0, w / 2, h / 2);
            int topRight = CountWatermarkPixels(bgra, w, w / 2, 0, w / 2, h / 2);
            int bottomLeft = CountWatermarkPixels(bgra, w, 0, h / 2, w / 2, h / 2);
            int bottomRight = CountWatermarkPixels(bgra, w, w / 2, h / 2, w / 2, h / 2);
            int[] counts = { topLeft, topRight, bottomLeft, bottomRight };
            int active = counts.Count(c => c > 10);
            Assert.Equal(1, active);
            if (top && left) Assert.True(topLeft > 10);
            if (top && !left) Assert.True(topRight > 10);
            if (!top && left) Assert.True(bottomLeft > 10);
            if (!top && !left) Assert.True(bottomRight > 10);
        });
    }

    [Fact]
    public void Apply_Tile_CoversAllQuadrants()
    {
        StaRunner.Run(() =>
        {
            const int w = 640, h = 480;
            BitmapSource source = TestPixels.MakeWhite(w, h);
            BitmapSource result = WatermarkRenderer.Apply(source, new WatermarkOptions("水印", WatermarkPosition.Tile, WatermarkOpacity.Medium));
            byte[] bgra = TestPixels.ReadBgra(result);
            Assert.True(CountWatermarkPixels(bgra, w, 0, 0, w / 2, h / 2) > 10);
            Assert.True(CountWatermarkPixels(bgra, w, w / 2, 0, w / 2, h / 2) > 10);
            Assert.True(CountWatermarkPixels(bgra, w, 0, h / 2, w / 2, h / 2) > 10);
            Assert.True(CountWatermarkPixels(bgra, w, w / 2, h / 2, w / 2, h / 2) > 10);
        });
    }

    [Fact]
    public void Apply_OpacityLevels_ChangeDarkness()
    {
        StaRunner.Run(() =>
        {
            const int w = 640, h = 480;
            BitmapSource source = TestPixels.MakeWhite(w, h);
            byte[] light = TestPixels.ReadBgra(WatermarkRenderer.Apply(source, new WatermarkOptions("测试水印", WatermarkPosition.BottomRight, WatermarkOpacity.Light)));
            byte[] medium = TestPixels.ReadBgra(WatermarkRenderer.Apply(source, new WatermarkOptions("测试水印", WatermarkPosition.BottomRight, WatermarkOpacity.Medium)));
            byte[] dark = TestPixels.ReadBgra(WatermarkRenderer.Apply(source, new WatermarkOptions("测试水印", WatermarkPosition.BottomRight, WatermarkOpacity.Dark)));

            int lightMin = MinRed(light, w, w / 2, h / 2, w / 2, h / 2);
            int mediumMin = MinRed(medium, w, w / 2, h / 2, w / 2, h / 2);
            int darkMin = MinRed(dark, w, w / 2, h / 2, w / 2, h / 2);
            Assert.True(lightMin < 250);
            Assert.True(mediumMin < lightMin, $"medium={mediumMin} light={lightMin}");
            Assert.True(darkMin < mediumMin, $"dark={darkMin} medium={mediumMin}");

            // 未叠加区域保持原样（不透明白底）。
            var untouched = TestPixels.At(dark, w, 10, 10);
            Assert.Equal((255, 255, 255, 255), untouched);
        });
    }

    private static int CountWatermarkPixels(byte[] bgra, int width, int x0, int y0, int w, int h)
    {
        int count = 0;
        for (int y = y0; y < y0 + h; y++)
        {
            for (int x = x0; x < x0 + w; x++)
            {
                var p = TestPixels.At(bgra, width, x, y);
                if (p.R < 248 || p.G < 248 || p.B < 248)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int MinRed(byte[] bgra, int width, int x0, int y0, int w, int h)
    {
        int min = 255;
        for (int y = y0; y < y0 + h; y++)
        {
            for (int x = x0; x < x0 + w; x++)
            {
                int r = TestPixels.At(bgra, width, x, y).R;
                if (r < min) min = r;
            }
        }

        return min;
    }
}

public class V16AutoRedactTests
{
    private static SensitiveKind? SingleKind(string text)
    {
        IReadOnlyList<SensitiveMatch> matches = SensitiveDataDetector.DetectLine(text);
        return matches.Count == 1 ? matches[0].Kind : null;
    }

    [Theory]
    [InlineData("13800138000")]
    [InlineData("手机 13800138000 结束")]
    [InlineData("138 0013 8000")]
    [InlineData("138-0013-8000")]
    [InlineData("电话：139 1234 5678。")]
    [InlineData("Tel 188-8888-8888, ok")]
    public void Detect_Phone_ValidVariants(string text)
    {
        Assert.Equal(SensitiveKind.Phone, SingleKind(text));
    }

    [Theory]
    [InlineData("12800138000")]
    [InlineData("1380013800")]
    [InlineData("138001380000")]
    [InlineData("1380013800a")]
    [InlineData("a13800138000")]
    [InlineData("138--0013-8000")]
    [InlineData("23800138000")]
    public void Detect_Phone_InvalidOrMisaligned_NotMatched(string text)
    {
        Assert.DoesNotContain(SensitiveDataDetector.DetectLine(text), m => m.Kind == SensitiveKind.Phone);
    }

    [Theory]
    [InlineData("11010519491231002X")]
    [InlineData("11010519491231002x")]
    [InlineData("身份证 110101199003071234 号")]
    [InlineData("110105 19491231 002X")]
    public void Detect_IdCard_ValidVariants(string text)
    {
        Assert.Equal(SensitiveKind.IdCard, SingleKind(text));
    }

    [Theory]
    [InlineData("11010519491331002X")] // 13 月
    [InlineData("110105194902300021")] // 2 月 30 日
    [InlineData("11010519491231002Y")] // 非法末位
    [InlineData("11010519491231002")]   // 17 位
    [InlineData("01010519491231002X")]  // 首位 0 非地区码
    [InlineData("1101051949123100219")] // 19 位超长
    public void Detect_IdCard_InvalidStructure_NotMatchedAsIdCard(string text)
    {
        Assert.DoesNotContain(SensitiveDataDetector.DetectLine(text), m => m.Kind == SensitiveKind.IdCard);
    }

    [Theory]
    [InlineData("user@example.com")]
    [InlineData("邮箱：first.last+tag@sub.example.co.uk，请查收")]
    [InlineData("user @ example.com")]
    [InlineData("user@example . com")]
    [InlineData("USER123@EXAMPLE.CN")]
    public void Detect_Email_ValidVariants(string text)
    {
        Assert.Equal(SensitiveKind.Email, SingleKind(text));
    }

    [Theory]
    [InlineData("user@example")]
    [InlineData("user@example.c")]
    [InlineData("@example.com")]
    [InlineData("user@@example.com")]
    [InlineData("user example.com")]
    public void Detect_Email_Invalid_NotMatched(string text)
    {
        Assert.DoesNotContain(SensitiveDataDetector.DetectLine(text), m => m.Kind == SensitiveKind.Email);
    }

    [Theory]
    [InlineData("6222021234567890")]
    [InlineData("6222 0212 3456 7890")]
    [InlineData("6222-0212-3456-7890")]
    [InlineData("6222021234567890123")] // 19 位
    [InlineData("卡号 6222 0212 3456 7890 123 结束")]
    public void Detect_BankCard_Valid16To19Digits(string text)
    {
        Assert.Equal(SensitiveKind.BankCard, SingleKind(text));
    }

    [Theory]
    [InlineData("622202123456789")]      // 15 位
    [InlineData("62220212345678901234")] // 20 位
    [InlineData("6222 0212 3456")]       // 12 位
    [InlineData("6222 0212 3456 789a")]  // 非纯数字
    public void Detect_BankCard_InvalidLength_NotMatched(string text)
    {
        Assert.DoesNotContain(SensitiveDataDetector.DetectLine(text), m => m.Kind == SensitiveKind.BankCard);
    }

    [Fact]
    public void Detect_MixedLine_ClassifiesAllKindsInOrder_WithExactSpans()
    {
        const string text = "手机 138 0013 8000，邮箱 test@example.com，身份证 11010519491231002X，卡号 6222 0212 3456 7890";
        IReadOnlyList<SensitiveMatch> matches = SensitiveDataDetector.DetectLine(text);
        Assert.Equal(new[] { SensitiveKind.Phone, SensitiveKind.Email, SensitiveKind.IdCard, SensitiveKind.BankCard }, matches.Select(m => m.Kind).ToArray());
        Assert.All(matches, m => Assert.Equal(m.Text.Length, m.Length));
        Assert.Equal("138 0013 8000", matches[0].Text);
        Assert.Equal("test@example.com", matches[1].Text);
        Assert.Equal("11010519491231002X", matches[2].Text);
        Assert.Equal("6222 0212 3456 7890", matches[3].Text);
        Assert.Equal(text.IndexOf("138 0013 8000", StringComparison.Ordinal), matches[0].Start);
    }

    [Fact]
    public void Detect_EmailContainingPhoneLikeDigits_IsOnlyEmail()
    {
        IReadOnlyList<SensitiveMatch> matches = SensitiveDataDetector.DetectLine("13800138000@qq.com");
        Assert.Single(matches);
        Assert.Equal(SensitiveKind.Email, matches[0].Kind);
    }

    [Fact]
    public void ComposeWithSpans_MatchesComposeText_AndMapsWordCharacterRanges()
    {
        var segments = new[]
        {
            new OcrSegment("138", new OcrRect(10, 10, 30, 20)),
            new OcrSegment("0013", new OcrRect(50, 10, 40, 20)),
            new OcrSegment("8000", new OcrRect(100, 10, 50, 20)),
        };
        string expected = OcrLineComposer.Compose(segments);
        IReadOnlyList<OcrMappedWord> words = OcrLineComposer.ComposeWithSpans(segments, out string actual);
        Assert.Equal(expected, actual);
        Assert.Equal("138 0013 8000", actual);
        Assert.Equal(3, words.Count);
        Assert.Equal((0, 3), (words[0].Start, words[0].Length));
        Assert.Equal((4, 4), (words[1].Start, words[1].Length));
        Assert.Equal((9, 4), (words[2].Start, words[2].Length));

        // 中文之间不插空格
        var cjk = new[]
        {
            new OcrSegment("手机", new OcrRect(0, 0, 40, 20)),
            new OcrSegment("号码", new OcrRect(42, 0, 40, 20)),
        };
        IReadOnlyList<OcrMappedWord> cjkWords = OcrLineComposer.ComposeWithSpans(cjk, out string cjkText);
        Assert.Equal("手机号码", cjkText);
        Assert.Equal((0, 2), (cjkWords[0].Start, cjkWords[0].Length));
        Assert.Equal((2, 2), (cjkWords[1].Start, cjkWords[1].Length));
    }

    [Fact]
    public void Planner_UsesUnionOfCoveredWordBoxes_ExpandsAndMapsToSelectionGlobalCoordinates()
    {
        var line = new OcrMappedLine(
            "电话 138 0013 8000 结束",
            new[]
            {
                new OcrMappedWord("电话", 0, 2, new OcrRect(0, 0, 40, 20)),
                new OcrMappedWord("138", 3, 3, new OcrRect(50, 4, 30, 20)),
                new OcrMappedWord("0013", 7, 4, new OcrRect(90, 6, 40, 18)),
                new OcrMappedWord("8000", 12, 4, new OcrRect(140, 4, 50, 20)),
                new OcrMappedWord("结束", 17, 2, new OcrRect(220, 0, 40, 20)),
            },
            new OcrRect(0, 0, 260, 24));
        var selection = new PixelRect(1000, 500, 400, 200);

        AutoRedactPlan plan = AutoRedactPlanner.Plan(new[] { line }, selection, expandPx: 3);
        Assert.Equal(1, plan.Count);
        AutoRedactRegion region = plan.Regions[0];
        Assert.Equal(SensitiveKind.Phone, region.Kind);
        // 词框并集 x 50..190, y 4..24；外扩 3 → 相对 (47,1,146,26)，全局起点 (1047,501)。
        Assert.Equal(new PixelRect(1047, 501, 146, 26), region.Bounds);
    }

    [Fact]
    public void Planner_ExpandClampsToSelectionBounds()
    {
        var line = new OcrMappedLine(
            "13800138000",
            new[] { new OcrMappedWord("13800138000", 0, 11, new OcrRect(0, 0, 110, 20)) },
            new OcrRect(0, 0, 110, 20));
        var selection = new PixelRect(100, 100, 100, 15);
        AutoRedactPlan plan = AutoRedactPlanner.Plan(new[] { line }, selection, expandPx: 4);
        Assert.Equal(new PixelRect(100, 100, 100, 15), plan.Regions[0].Bounds);
    }

    [Fact]
    public void Planner_InvalidWordRect_FallsBackToLineRect()
    {
        var line = new OcrMappedLine(
            "a@b.com",
            new[]
            {
                new OcrMappedWord("a@b.com", 0, 7, new OcrRect(0, 0, 0, 0)),
            },
            new OcrRect(20, 30, 80, 20));
        AutoRedactPlan plan = AutoRedactPlanner.Plan(new[] { line }, new PixelRect(0, 0, 300, 300), expandPx: 2);
        Assert.Single(plan.Regions);
        Assert.Equal(SensitiveKind.Email, plan.Regions[0].Kind);
        Assert.Equal(new PixelRect(18, 28, 84, 24), plan.Regions[0].Bounds);
    }

    [Fact]
    public void Planner_NoValidWordOrLineRect_SkipsRegion()
    {
        var line = new OcrMappedLine(
            "a@b.com",
            new[] { new OcrMappedWord("a@b.com", 0, 7, new OcrRect(0, 0, 0, 0)) },
            new OcrRect(0, 0, 0, 0));
        Assert.Equal(0, AutoRedactPlanner.Plan(new[] { line }, new PixelRect(0, 0, 300, 300)).Count);
        Assert.Equal(0, AutoRedactPlanner.Plan(Array.Empty<OcrMappedLine>(), new PixelRect(0, 0, 300, 300)).Count);
    }

    [Fact]
    public void Planner_NoSensitiveText_ReturnsEmpty()
    {
        var line = new OcrMappedLine(
            "今天天气不错 hello world 12345",
            new[] { new OcrMappedWord("今天天气不错", 0, 6, new OcrRect(0, 0, 120, 20)) },
            new OcrRect(0, 0, 240, 20));
        AutoRedactPlan plan = AutoRedactPlanner.Plan(new[] { line }, new PixelRect(0, 0, 300, 300));
        Assert.Equal(0, plan.Count);
        Assert.Empty(plan.Regions);
        Assert.Equal(string.Empty, plan.FormatSummary());
    }

    [Fact]
    public void Plan_SummaryAndCounts_FollowFixedOrder()
    {
        var lines = new[]
        {
            new OcrMappedLine("13800138000", new[] { new OcrMappedWord("13800138000", 0, 11, new OcrRect(0, 0, 100, 20)) }, new OcrRect(0, 0, 100, 20)),
            new OcrMappedLine("a@b.com c@d.com", new[] { new OcrMappedWord("a@b.com", 0, 7, new OcrRect(0, 30, 70, 20)), new OcrMappedWord("c@d.com", 8, 7, new OcrRect(80, 30, 70, 20)) }, new OcrRect(0, 30, 150, 20)),
            new OcrMappedLine("6222 0212 3456 7890", new[] { new OcrMappedWord("6222021234567890", 0, 16, new OcrRect(0, 60, 150, 20)) }, new OcrRect(0, 60, 150, 20)),
        };
        var spaced = new[]
        {
            lines[0],
            lines[1],
            new OcrMappedLine(
                "6222 0212 3456 7890",
                new[] { new OcrMappedWord("6222", 0, 4, new OcrRect(0, 60, 30, 20)), new OcrMappedWord("0212", 5, 4, new OcrRect(36, 60, 30, 20)), new OcrMappedWord("3456", 10, 4, new OcrRect(72, 60, 30, 20)), new OcrMappedWord("7890", 15, 4, new OcrRect(108, 60, 30, 20)) },
                new OcrRect(0, 60, 140, 20)),
        };
        AutoRedactPlan plan2 = AutoRedactPlanner.Plan(spaced, new PixelRect(0, 0, 300, 300));
        Assert.Equal(4, plan2.Count);
        Assert.Equal(new Dictionary<SensitiveKind, int>
        {
            [SensitiveKind.Phone] = 1,
            [SensitiveKind.Email] = 2,
            [SensitiveKind.BankCard] = 1,
        }, plan2.CountByKind());
        Assert.Equal("已自动打码 4 处：手机号 ×1、邮箱 ×2、银行卡号 ×1", plan2.FormatSummary());
    }
}

public class V16FixedRegionAndHotkeyTests
{
    [Theory]
    [InlineData(0, 0, 800, 600, true)]
    [InlineData(-1920, 100, 800, 600, true)]
    [InlineData(0, 0, 0, 600, false)]
    [InlineData(0, 0, 800, -1, false)]
    [InlineData(2000000, 0, 10, 10, false)]
    public void FixedRegionRules_IsValid(int x, int y, int w, int h, bool expected)
    {
        Assert.Equal(expected, FixedRegionRules.IsValid(new PixelRect(x, y, w, h)));
    }

    [Fact]
    public void FixedRegionRules_WithinAnyMonitor_RequiresFullyInsideSingleMonitor()
    {
        PixelRect[] monitors = { new(0, 0, 1920, 1080), new(1920, 0, 1920, 1080) };
        Assert.True(FixedRegionRules.IsWithinAnyMonitor(new PixelRect(0, 0, 800, 600), monitors));
        Assert.True(FixedRegionRules.IsWithinAnyMonitor(new PixelRect(1920, 100, 800, 600), monitors));
        Assert.True(FixedRegionRules.IsWithinAnyMonitor(new PixelRect(1920, 480, 1920, 600), monitors));
        // 跨屏区域不视为有效固定区域（需完整落在一个显示器内）。
        Assert.False(FixedRegionRules.IsWithinAnyMonitor(new PixelRect(1800, 100, 400, 300), monitors));
        Assert.False(FixedRegionRules.IsWithinAnyMonitor(new PixelRect(100, 1000, 800, 600), monitors));
        Assert.False(FixedRegionRules.IsWithinAnyMonitor(new PixelRect(-10, 0, 100, 100), monitors));

        Assert.Equal(new PixelRect(1920, 0, 1920, 1080), FixedRegionRules.FindContainingMonitor(new PixelRect(2000, 100, 200, 200), monitors));
        Assert.Null(FixedRegionRules.FindContainingMonitor(new PixelRect(1800, 100, 400, 300), monitors));
    }

    [Fact]
    public void FixedRegionRules_Format()
    {
        Assert.Equal("(120, 80) 800×600", FixedRegionRules.Format(new PixelRect(120, 80, 800, 600)));
    }

    [Fact]
    public void SettingsCodec_FixedRegionHotkeyNormalize()
    {
        Assert.Equal("Ctrl+Alt+F", SettingsCodec.NormalizeFixedRegionHotkey("ctrl+alt+f"));
        Assert.Equal("Ctrl+Shift+F8", SettingsCodec.NormalizeFixedRegionHotkey("Ctrl+Shift+F8"));
        Assert.Equal(string.Empty, SettingsCodec.NormalizeFixedRegionHotkey("  "));
        Assert.Equal("Ctrl+Alt+F", SettingsCodec.NormalizeFixedRegionHotkey("bad+"));
        Assert.Equal("Ctrl+Alt+F", SettingsCodec.NormalizeFixedRegionHotkey("Ctrl+Alt"));
    }

    [Fact]
    public void HotkeySetRules_FindConflict_AllPairsAndDisabledIgnored()
    {
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+F", out HotkeyGesture f, out _));
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+A", out HotkeyGesture a, out _));
        Assert.True(HotkeyGesture.TryParse("Alt+A", out HotkeyGesture primary, out _));

        Assert.Null(HotkeySetRules.FindConflict(primary, a, f));
        Assert.Null(HotkeySetRules.FindConflict(primary, null, null));
        Assert.Null(HotkeySetRules.FindConflict(primary, f, null));

        Assert.NotNull(HotkeySetRules.FindConflict(primary, primary, f));
        Assert.NotNull(HotkeySetRules.FindConflict(primary, a, primary));
        Assert.NotNull(HotkeySetRules.FindConflict(primary, a, a));
        Assert.Contains("固定区域截图热键不能与截图热键相同", HotkeySetRules.FindConflict(primary, a, primary));
        Assert.Contains("固定区域截图热键不能与全屏截图热键相同", HotkeySetRules.FindConflict(primary, a, a));
        Assert.Contains("全屏截图热键不能与截图热键相同", HotkeySetRules.FindConflict(primary, primary, f));
    }

    [Fact]
    public void HotkeySetRules_BuildTransition_ChangedPlanOrdersUnregisterRegisterRollback()
    {
        Assert.True(HotkeyGesture.TryParse("Alt+A", out HotkeyGesture pOld, out _));
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+A", out HotkeyGesture fOld, out _));
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+F", out HotkeyGesture xOld, out _));
        Assert.True(HotkeyGesture.TryParse("Ctrl+Shift+F8", out HotkeyGesture xNew, out _));

        // 仅固定区域热键变更：先按主→全屏→固定顺序注销已注册项，再按同顺序注册新值；回滚目标为原值中已注册项。
        HotkeySetTransition changed = HotkeySetRules.BuildTransition(pOld, true, fOld, true, xOld, true, pOld, fOld, xNew);
        Assert.True(changed.AnyValueChanged);
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Fullscreen, HotkeySlot.FixedRegion }, changed.UnregisterOrder.ToArray());
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Fullscreen, HotkeySlot.FixedRegion }, changed.RegisterOrder.Select(t => t.Slot).ToArray());
        Assert.Equal(xNew, changed.RegisterOrder[2].Gesture);
        Assert.Equal(xOld, changed.RollbackRegisterOrder[2].Gesture);
        Assert.Equal(3, changed.RollbackRegisterOrder.Count);

        // 清空禁用固定区域热键：注册列表仅保留仍启用的主/全屏；回滚仍包含三个原热键（原固定区域已注册）。
        HotkeySetTransition disabled = HotkeySetRules.BuildTransition(pOld, true, fOld, true, xOld, true, pOld, fOld, null);
        Assert.True(disabled.AnyValueChanged);
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Fullscreen }, disabled.RegisterOrder.Select(t => t.Slot).ToArray());
        Assert.Equal(3, disabled.RollbackRegisterOrder.Count);

        // 原本未注册的槽位不进入注销/回滚列表，但仍进入新值注册列表。
        HotkeySetTransition retry = HotkeySetRules.BuildTransition(pOld, true, null, false, null, false, pOld, fOld, xNew);
        Assert.True(retry.AnyValueChanged);
        Assert.Equal(new[] { HotkeySlot.Primary }, retry.UnregisterOrder.ToArray());
        Assert.Equal(new[] { HotkeySlot.Primary, HotkeySlot.Fullscreen, HotkeySlot.FixedRegion }, retry.RegisterOrder.Select(t => t.Slot).ToArray());
        Assert.Equal(new[] { HotkeySlot.Primary }, retry.RollbackRegisterOrder.Select(t => t.Slot).ToArray());
    }

    [Fact]
    public void HotkeySetRules_BuildTransition_NoValueChangeReturnsEmptyPlan()
    {
        Assert.True(HotkeyGesture.TryParse("Alt+A", out HotkeyGesture p, out _));
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+A", out HotkeyGesture f, out _));
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+F", out HotkeyGesture x, out _));
        HotkeySetTransition same = HotkeySetRules.BuildTransition(p, true, f, false, x, true, p, f, x);
        Assert.False(same.AnyValueChanged);
        Assert.Empty(same.UnregisterOrder);
        Assert.Empty(same.RegisterOrder);
        Assert.Empty(same.RollbackRegisterOrder);
    }

    [Fact]
    public void ToolbarLayout_IncludesAutoRedact_InCaptureGroup_AndLeftAlignedRows()
    {
        Assert.Equal(30, ToolbarLayout.ButtonCount);
        Assert.Equal(1680, ToolbarLayout.MaxWidthFloorDip, 6);
        Assert.Equal(1602, ToolbarLayout.EstimatedIconsOnlyWidthDip, 6);
        Assert.Equal(65, ToolbarLayout.EstimatedLabelCharsTotal);
        Assert.Equal(2812, ToolbarLayout.EstimatedLabelsWidthDip, 6);
        Assert.Equal(64, ToolbarLayout.GroupedLabelCharsTotal);
        Assert.Equal(58, ToolbarLayout.MainLabelCharsTotal);

        // v0.24：不移动按钮分组；自动打码/识别二维码仍在第一行捕获扩展组内（5 键整组不拆）。
        ToolbarGroupSpec capture = ToolbarLayout.MainGroups.Single(g => g.Id == ToolbarGroupId.Capture);
        Assert.Equal(5, capture.ButtonCount);
        Assert.Equal(18, capture.LabelChars);
        Assert.Equal(552, ToolbarLayout.GroupWidthDip(capture, true), 6);
        Assert.Equal(250, ToolbarLayout.GroupWidthDip(capture, false), 6);

        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, true);
        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(1600, layout.ToolbarWidthDip, 6);
        Assert.Equal(1578, layout.InnerWidthDip, 6);
        Assert.Equal(1578, layout.RowWidthsDip[0], 6);
        Assert.Equal(1198, layout.RowWidthsDip[1], 6);
        Assert.Equal(1026, layout.GetGroup(ToolbarGroupId.Capture).XDip, 6);
        Assert.Equal(552, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.Capture));
        // 第二行：左侧颜色（5 色+自定义）0..488、线宽 488..726、撤销重做 726..918 左对齐紧挨；
        // 操作组右对齐 1298..1578（与第一行右端对齐），左侧组与操作组之间空白 380 保留。
        Assert.Equal(1298, layout.GetGroup(ToolbarGroupId.Actions).XDip, 6);
        Assert.Equal(488, layout.GetGroup(ToolbarGroupId.Colors).WidthDip, 6);
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.Widths).XDip - (layout.GetGroup(ToolbarGroupId.Colors).XDip + 488), 4);
        Assert.Equal(0, layout.GetGroup(ToolbarGroupId.History).XDip - (layout.GetGroup(ToolbarGroupId.Widths).XDip + 238), 4);
        Assert.Equal(380, layout.GetGroup(ToolbarGroupId.Actions).XDip - (layout.GetGroup(ToolbarGroupId.History).XDip + 192), 4);
        Assert.Equal(layout.InnerWidthDip, layout.GetGroup(ToolbarGroupId.Actions).XDip + 280, 6);
    }
}
