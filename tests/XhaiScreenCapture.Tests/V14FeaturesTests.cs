using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

/// <summary>
/// v0.14 纯逻辑回归：设置新增字段（延时/全屏热键/包含指针/隐藏贴图）、标注编辑（选择命中/平移/改色/改线宽/改文字）、
/// 统一撤销重做（Add/Replace/RemoveAt）与工具栏 27 按钮布局模型。
/// </summary>
public class V14SettingsTests
{
    [Fact]
    public void Defaults_ForNewFields_MatchSpecification()
    {
        AppSettings d = AppSettings.Default;
        Assert.Equal(0, d.CaptureDelaySeconds);
        Assert.Equal("Ctrl+Alt+A", d.FullscreenHotkey);
        Assert.False(d.IncludeCursor);
        Assert.False(d.HidePinsOnCapture);
        Assert.Equal(new[] { 0, 3, 5, 10 }, AppSettings.CaptureDelayOptions.ToArray());
        Assert.Equal("Ctrl+Alt+A", AppSettings.DefaultFullscreenHotkey);
        Assert.True(AppSettings.IsValidCaptureDelay(0));
        Assert.True(AppSettings.IsValidCaptureDelay(3));
        Assert.True(AppSettings.IsValidCaptureDelay(5));
        Assert.True(AppSettings.IsValidCaptureDelay(10));
        Assert.False(AppSettings.IsValidCaptureDelay(1));
        Assert.False(AppSettings.IsValidCaptureDelay(-3));
        Assert.False(AppSettings.IsValidCaptureDelay(15));
    }

    [Fact]
    public void Parse_LegacyV013File_DefaultsNewFieldsWithoutWarnings()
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
          "fileNameTemplate": "{type}_{yyyyMMdd}_{HHmmss}"
        }
        """;
        SettingsParseResult result = SettingsCodec.Parse(legacy);

        Assert.Empty(result.Warnings);
        Assert.Equal(0, result.Settings.CaptureDelaySeconds);
        Assert.Equal("Ctrl+Alt+A", result.Settings.FullscreenHotkey);
        Assert.False(result.Settings.IncludeCursor);
        Assert.False(result.Settings.HidePinsOnCapture);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    public void Parse_CaptureDelay_ValidValues(int seconds)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "captureDelaySeconds": {{seconds}} }""");
        Assert.Empty(result.Warnings);
        Assert.Equal(seconds, result.Settings.CaptureDelaySeconds);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("-3")]
    [InlineData("4")]
    [InlineData("7")]
    [InlineData("15")]
    [InlineData("\"3\"")]
    [InlineData("true")]
    [InlineData("3.5")]
    [InlineData("null")]
    public void Parse_CaptureDelay_InvalidFallsBackZeroWithWarning(string raw)
    {
        SettingsParseResult result = SettingsCodec.Parse($$"""{ "captureDelaySeconds": {{raw}} }""");
        Assert.Equal(0, result.Settings.CaptureDelaySeconds);
        Assert.Contains(result.Warnings, w => w.Contains("captureDelaySeconds", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_FullscreenHotkey_ValidNormalizesAndEmptyDisables()
    {
        SettingsParseResult normalized = SettingsCodec.Parse("""{ "fullscreenHotkey": "ctrl + alt + b" }""");
        Assert.Empty(normalized.Warnings);
        Assert.Equal("Ctrl+Alt+B", normalized.Settings.FullscreenHotkey);

        SettingsParseResult disabled = SettingsCodec.Parse("""{ "fullscreenHotkey": "" }""");
        Assert.Empty(disabled.Warnings);
        Assert.Equal(string.Empty, disabled.Settings.FullscreenHotkey);

        SettingsParseResult spaces = SettingsCodec.Parse("""{ "fullscreenHotkey": "   " }""");
        Assert.Empty(spaces.Warnings);
        Assert.Equal(string.Empty, spaces.Settings.FullscreenHotkey);
    }

    [Theory]
    [InlineData("""{ "fullscreenHotkey": "Ctrl+" }""")]
    [InlineData("""{ "fullscreenHotkey": "Ctrl+Alt" }""")]
    [InlineData("""{ "fullscreenHotkey": 123 }""")]
    [InlineData("""{ "fullscreenHotkey": null }""")]
    [InlineData("""{ "fullscreenHotkey": true }""")]
    public void Parse_FullscreenHotkey_InvalidFallsBackDefaultWithWarning(string json)
    {
        SettingsParseResult result = SettingsCodec.Parse(json);
        Assert.Equal("Ctrl+Alt+A", result.Settings.FullscreenHotkey);
        Assert.Contains(result.Warnings, w => w.Contains("fullscreenHotkey", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_NewBooleans_ValidAndInvalid()
    {
        SettingsParseResult valid = SettingsCodec.Parse("""{ "includeCursor": true, "hidePinsOnCapture": true }""");
        Assert.Empty(valid.Warnings);
        Assert.True(valid.Settings.IncludeCursor);
        Assert.True(valid.Settings.HidePinsOnCapture);

        SettingsParseResult invalid = SettingsCodec.Parse("""{ "includeCursor": "yes", "hidePinsOnCapture": 1 }""");
        Assert.False(invalid.Settings.IncludeCursor);
        Assert.False(invalid.Settings.HidePinsOnCapture);
        Assert.Equal(2, invalid.Warnings.Count);
        Assert.Contains(invalid.Warnings, w => w.Contains("includeCursor", StringComparison.Ordinal));
        Assert.Contains(invalid.Warnings, w => w.Contains("hidePinsOnCapture", StringComparison.Ordinal));
    }

    [Fact]
    public void SerializeAndParse_NewFields_RoundTrip()
    {
        var settings = new AppSettings
        {
            Hotkey = "Alt+A",
            CaptureDelaySeconds = 5,
            FullscreenHotkey = "Ctrl+Shift+F9",
            IncludeCursor = true,
            HidePinsOnCapture = true,
        };

        string json = SettingsCodec.Serialize(settings);

        Assert.Contains("\"captureDelaySeconds\": 5", json);
        Assert.Contains("\"fullscreenHotkey\": \"Ctrl+Shift+F9\"", json);
        Assert.Contains("\"includeCursor\": true", json);
        Assert.Contains("\"hidePinsOnCapture\": true", json);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(settings, parsed.Settings);
    }

    [Fact]
    public void Serialize_Default_WritesAllNewFieldsWithDefaults()
    {
        string json = SettingsCodec.Serialize(AppSettings.Default);
        Assert.Contains("\"captureDelaySeconds\": 0", json);
        Assert.Contains("\"fullscreenHotkey\": \"Ctrl+Alt+A\"", json);
        Assert.Contains("\"includeCursor\": false", json);
        Assert.Contains("\"hidePinsOnCapture\": false", json);
        Assert.Equal(AppSettings.Default, SettingsCodec.Parse(json).Settings);
    }

    [Fact]
    public void Serialize_NormalizesInvalidAndDisabledValues()
    {
        string disabledJson = SettingsCodec.Serialize(new AppSettings { FullscreenHotkey = "   ", CaptureDelaySeconds = 7 });
        Assert.Contains("\"fullscreenHotkey\": \"\"", disabledJson);
        Assert.Contains("\"captureDelaySeconds\": 0", disabledJson);

        string invalidJson = SettingsCodec.Serialize(new AppSettings { FullscreenHotkey = "Ctrl+" });
        Assert.Contains("\"fullscreenHotkey\": \"Ctrl+Alt+A\"", invalidJson);
    }

    [Fact]
    public void SerializeAndParse_DisabledFullscreenHotkey_RoundTripsEmpty()
    {
        var settings = new AppSettings { FullscreenHotkey = string.Empty, CaptureDelaySeconds = 10 };
        string json = SettingsCodec.Serialize(settings);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(string.Empty, parsed.Settings.FullscreenHotkey);
        Assert.Equal(10, parsed.Settings.CaptureDelaySeconds);
    }
}

public class V14AnnotationEditingTests
{
    private static readonly PixelPoint P = new(100, 100);

    private static Annotation[] AllTypes() => new Annotation[]
    {
        new RectangleAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)) { Color = RgbColor.Red, Width = StrokeWidthTier.Medium },
        new EllipseAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)) { Color = RgbColor.Yellow, Width = StrokeWidthTier.Thin },
        new ArrowAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)) { Color = RgbColor.Green, Width = StrokeWidthTier.Thick },
        new LineAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)) { Color = RgbColor.Blue, Width = StrokeWidthTier.Medium },
        new FreehandAnnotation(new[] { new PixelPoint(50, 40), new PixelPoint(80, 60), new PixelPoint(120, 100) }) { Color = RgbColor.White, Width = StrokeWidthTier.Thin },
        new MosaicAnnotation(new[] { new PixelPoint(50, 40), new PixelPoint(80, 60) }, blockSize: 12) { Color = RgbColor.Red },
        new HighlighterAnnotation(new[] { new PixelPoint(50, 40), new PixelPoint(80, 60), new PixelPoint(120, 100) }) { Color = RgbColor.Yellow, Width = StrokeWidthTier.Thick },
        new TextAnnotation(new PixelPoint(50, 40), "你好 ABC") { Color = RgbColor.Blue, Width = StrokeWidthTier.Thin },
        new CounterAnnotation(new PixelPoint(80, 60), 7) { Color = RgbColor.Green, Width = StrokeWidthTier.Medium },
        new RegionMosaicAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120), blockSize: 11) { Color = RgbColor.White },
    };

    [Fact]
    public void Translate_AllTenTypes_ShiftsGeometryAndPreservesStyleAndMetadata()
    {
        Annotation[] originals = AllTypes();
        const int dx = 17;
        const int dy = -9;

        foreach (Annotation original in originals)
        {
            Annotation moved = AnnotationEditing.Translate(original, dx, dy);
            Assert.Equal(original.GetType(), moved.GetType());
            Assert.Equal(original.Tool, moved.Tool);
            Assert.Equal(original.Color, moved.Color);
            Assert.Equal(original.Width, moved.Width);
            Assert.NotEqual(original, moved);
            Assert.NotEqual(ToolKind.Select, original.Tool);

            switch (original, moved)
            {
                case (RectangleAnnotation a, RectangleAnnotation b):
                    Assert.Equal(new PixelPoint(a.Start.X + dx, a.Start.Y + dy), b.Start);
                    Assert.Equal(new PixelPoint(a.End.X + dx, a.End.Y + dy), b.End);
                    break;
                case (EllipseAnnotation a, EllipseAnnotation b):
                    Assert.Equal(new PixelPoint(a.Start.X + dx, a.Start.Y + dy), b.Start);
                    Assert.Equal(new PixelPoint(a.End.X + dx, a.End.Y + dy), b.End);
                    break;
                case (ArrowAnnotation a, ArrowAnnotation b):
                    Assert.Equal(new PixelPoint(a.Start.X + dx, a.Start.Y + dy), b.Start);
                    Assert.Equal(new PixelPoint(a.End.X + dx, a.End.Y + dy), b.End);
                    break;
                case (LineAnnotation a, LineAnnotation b):
                    Assert.Equal(new PixelPoint(a.Start.X + dx, a.Start.Y + dy), b.Start);
                    Assert.Equal(new PixelPoint(a.End.X + dx, a.End.Y + dy), b.End);
                    break;
                case (FreehandAnnotation a, FreehandAnnotation b):
                    Assert.Equal(a.Points.Select(p => new PixelPoint(p.X + dx, p.Y + dy)).ToArray(), b.Points.ToArray());
                    break;
                case (MosaicAnnotation a, MosaicAnnotation b):
                    Assert.Equal(a.Points.Select(p => new PixelPoint(p.X + dx, p.Y + dy)).ToArray(), b.Points.ToArray());
                    Assert.Equal(12, b.BlockSize);
                    break;
                case (HighlighterAnnotation a, HighlighterAnnotation b):
                    Assert.Equal(a.Points.Select(p => new PixelPoint(p.X + dx, p.Y + dy)).ToArray(), b.Points.ToArray());
                    break;
                case (TextAnnotation a, TextAnnotation b):
                    Assert.Equal(new PixelPoint(a.Position.X + dx, a.Position.Y + dy), b.Position);
                    Assert.Equal(a.Text, b.Text);
                    break;
                case (CounterAnnotation a, CounterAnnotation b):
                    Assert.Equal(new PixelPoint(a.Center.X + dx, a.Center.Y + dy), b.Center);
                    Assert.Equal(a.Number, b.Number);
                    break;
                case (RegionMosaicAnnotation a, RegionMosaicAnnotation b):
                    Assert.Equal(new PixelPoint(a.Start.X + dx, a.Start.Y + dy), b.Start);
                    Assert.Equal(new PixelPoint(a.End.X + dx, a.End.Y + dy), b.End);
                    Assert.Equal(11, b.BlockSize);
                    break;
                default:
                    Assert.Fail($"未覆盖的类型：{original.GetType().Name}");
                    break;
            }
        }

        // 原点平移 0 返回同一实例；Freehand 原数组不被修改。
        Annotation unchanged = AnnotationEditing.Translate(originals[4], 0, 0);
        Assert.Same(originals[4], unchanged);
        Assert.Equal(new PixelPoint(50, 40), ((FreehandAnnotation)originals[4]).Points[0]);
    }

    [Fact]
    public void RecolorRestyleAndWithText_AllTypes_PreserveGeometry()
    {
        foreach (Annotation original in AllTypes())
        {
            Annotation recolored = AnnotationEditing.Recolor(original, RgbColor.Blue);
            Assert.Equal(RgbColor.Blue, recolored.Color);
            Assert.Equal(original.Width, recolored.Width);

            Assert.Equal(AnnotationEditing.GetBounds(original, 1.0), AnnotationEditing.GetBounds(recolored, 1.0));

            Annotation restyled = AnnotationEditing.Restyle(original, StrokeWidthTier.Thick);
            Assert.Equal(StrokeWidthTier.Thick, restyled.Width);
            Assert.Equal(original.Color, restyled.Color);
            Assert.Equal(AnnotationEditing.Translate(original, 0, 0), original);
        }

        var text = new TextAnnotation(new PixelPoint(10, 20), "旧文字") { Color = RgbColor.Red, Width = StrokeWidthTier.Thin };
        TextAnnotation updated = AnnotationEditing.WithText(text, "新文字");
        Assert.Equal("新文字", updated.Text);
        Assert.Equal(text.Position, updated.Position);
        Assert.Equal(text.Color, updated.Color);
        Assert.Equal(text.Width, updated.Width);
        Assert.Equal("旧文字", text.Text);
    }

    [Fact]
    public void HitTest_AllTenTypes_AndTopmostOrdering()
    {
        // 矩形/椭圆/区域马赛克：点击内部命中。
        Assert.True(AnnotationEditing.HitTestAnnotation(new RectangleAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)), new PixelPoint(100, 80), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(new EllipseAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)), new PixelPoint(100, 80), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(new EllipseAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)), new PixelPoint(51, 41), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(new RegionMosaicAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)), new PixelPoint(100, 80), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(new RegionMosaicAnnotation(new PixelPoint(50, 40), new PixelPoint(150, 120)), new PixelPoint(300, 80), 1.0));

        // 直线/箭头：沿线段命中，远离不命中。
        var line = new LineAnnotation(new PixelPoint(50, 50), new PixelPoint(150, 50));
        var arrow = new ArrowAnnotation(new PixelPoint(50, 50), new PixelPoint(150, 50));
        Assert.True(AnnotationEditing.HitTestAnnotation(line, new PixelPoint(100, 53), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(line, new PixelPoint(100, 90), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(arrow, new PixelPoint(100, 52), 1.0));

        // 画笔/高亮/马赛克：点集折线容差命中。
        var freehand = new FreehandAnnotation(new[] { new PixelPoint(50, 50), new PixelPoint(100, 50), new PixelPoint(100, 100) });
        var highlighter = new HighlighterAnnotation(new[] { new PixelPoint(50, 50), new PixelPoint(100, 50) });
        var mosaic = new MosaicAnnotation(new[] { new PixelPoint(50, 50), new PixelPoint(100, 50) });
        Assert.True(AnnotationEditing.HitTestAnnotation(freehand, new PixelPoint(75, 52), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(freehand, new PixelPoint(101, 80), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(freehand, new PixelPoint(140, 80), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(highlighter, new PixelPoint(75, 60), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(mosaic, new PixelPoint(75, 65), 1.0));

        // 文字：点击排版区域命中，远离不命中。
        var text = new TextAnnotation(new PixelPoint(50, 40), "你好世界");
        Assert.True(AnnotationEditing.HitTestAnnotation(text, new PixelPoint(70, 55), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(text, new PixelPoint(300, 55), 1.0));

        // 序号：点击圆标命中，外圈不命中。
        var counter = new CounterAnnotation(new PixelPoint(80, 80), 1);
        Assert.True(AnnotationEditing.HitTestAnnotation(counter, new PixelPoint(85, 85), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(counter, new PixelPoint(200, 200), 1.0));

        // 顶层优先：后绘制的标注先命中。
        Annotation[] stack =
        {
            new RectangleAnnotation(new PixelPoint(0, 0), new PixelPoint(200, 200)),
            new EllipseAnnotation(new PixelPoint(50, 50), new PixelPoint(150, 150)),
            new CounterAnnotation(new PixelPoint(100, 100), 1),
        };
        Assert.Equal(2, AnnotationEditing.HitTest(stack, new PixelPoint(100, 100), 1.0));
        Assert.Equal(1, AnnotationEditing.HitTest(stack, new PixelPoint(60, 100), 1.0));
        Assert.Equal(0, AnnotationEditing.HitTest(stack, new PixelPoint(10, 10), 1.0));
        Assert.Equal(-1, AnnotationEditing.HitTest(stack, new PixelPoint(500, 500), 1.0));
        Assert.Equal(-1, AnnotationEditing.HitTest(Array.Empty<Annotation>(), new PixelPoint(0, 0), 1.0));
    }

    [Fact]
    public void Bounds_ContainGeometryAcrossTypesAndRenderScale()
    {
        Annotation[] all = AllTypes();
        foreach (Annotation annotation in all)
        {
            PixelRect b = AnnotationEditing.GetBounds(annotation, 1.0);
            Assert.False(b.IsEmpty, annotation.Tool.ToString());
            Assert.True(b.Width > 0 && b.Height > 0);
        }

        // 文本框覆盖文本、随 DPI 缩放；平移后的标注 bounds 同步平移。
        var text = new TextAnnotation(new PixelPoint(100, 100), "测试");
        PixelRect b1 = AnnotationEditing.GetBounds(text, 1.0);
        PixelRect b2 = AnnotationEditing.GetBounds(text, 1.5);
        Assert.True(b2.Width > b1.Width);
        Assert.True(b2.Height > b1.Height);
        PixelRect moved = AnnotationEditing.GetBounds(AnnotationEditing.Translate(text, 20, 30), 1.0);
        Assert.Equal(b1.X + 20, moved.X);
        Assert.Equal(b1.Y + 30, moved.Y);
        Assert.Equal(b1.Width, moved.Width);
        Assert.Equal(b1.Height, moved.Height);

        // 序号 bounds 包围圆心。
        var counter = new CounterAnnotation(new PixelPoint(100, 100), 1);
        PixelRect cb = AnnotationEditing.GetBounds(counter, 1.0);
        Assert.True(cb.Contains(new PixelPoint(100, 100)));
    }

    [Fact]
    public void HitTest_UsesRenderScaleForToleranceAndTextSize()
    {
        var line = new LineAnnotation(new PixelPoint(0, 0), new PixelPoint(100, 0));
        // 100% 时距线 14 DIP 不命中；150% 时容差与线宽按 1.5 倍缩放 -> 命中（14 <= (3.5+5)*1.5=12.75? 取更远点验证）
        Assert.False(AnnotationEditing.HitTestAnnotation(line, new PixelPoint(50, 12), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(line, new PixelPoint(50, 10), 1.0));
        Assert.True(AnnotationEditing.HitTestAnnotation(line, new PixelPoint(50, 14), 1.5));

        var text = new TextAnnotation(new PixelPoint(0, 0), "Hello");
        Assert.True(AnnotationEditing.HitTestAnnotation(text, new PixelPoint(60, 10), 1.0));
        Assert.False(AnnotationEditing.HitTestAnnotation(text, new PixelPoint(200, 10), 1.0));
    }
}

public class V14AnnotationHistoryEditingTests
{
    private static RectangleAnnotation Rect(int x) => new(new PixelPoint(x, x), new PixelPoint(x + 30, x + 20));

    [Fact]
    public void Replace_UndoRedo_RestoresPreviousAndUpdated()
    {
        var history = new AnnotationHistory();
        history.Add(Rect(10));
        history.Add(Rect(50));
        RectangleAnnotation moved = (RectangleAnnotation)AnnotationEditing.Translate(history[1], 25, -10);

        Assert.True(history.Replace(1, moved));
        Assert.Equal(2, history.AppliedCount);
        Assert.Equal(3, history.UndoCount);
        Assert.Equal(moved, history[1]);

        Assert.True(history.Undo());
        Assert.Equal(Rect(50), history[1]);
        Assert.Equal(1, history.RedoCount);

        Assert.True(history.Redo());
        Assert.Equal(moved, history[1]);
        Assert.Equal(0, history.RedoCount);
    }

    [Fact]
    public void Replace_SameValue_DoesNotPushHistory()
    {
        var history = new AnnotationHistory();
        history.Add(Rect(10));
        int beforeUndo = history.UndoCount;
        Assert.False(history.Replace(0, Rect(10)));
        Assert.Equal(beforeUndo, history.UndoCount);
    }

    [Fact]
    public void RecolorRestyleText_AreUndoableAndKeepOrder()
    {
        var history = new AnnotationHistory();
        history.Add(new RectangleAnnotation(new PixelPoint(0, 0), new PixelPoint(50, 50)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thin });
        history.Add(new TextAnnotation(new PixelPoint(10, 10), "旧") { Color = RgbColor.Yellow, Width = StrokeWidthTier.Medium });

        Assert.True(history.Replace(0, AnnotationEditing.Recolor(history[0], RgbColor.Blue)));
        Assert.True(history.Replace(1, AnnotationEditing.Restyle(history[1], StrokeWidthTier.Thick)));
        Assert.True(history.Replace(1, AnnotationEditing.WithText((TextAnnotation)history[1], "新")));

        Assert.Equal(2, history.AppliedCount);
        Assert.Equal(RgbColor.Blue, history[0].Color);
        Assert.Equal("新", ((TextAnnotation)history[1]).Text);
        Assert.Equal(StrokeWidthTier.Thick, history[1].Width);
        Assert.Equal(5, history.UndoCount);

        history.Undo();
        Assert.Equal("旧", ((TextAnnotation)history[1]).Text);
        Assert.Equal(StrokeWidthTier.Thick, history[1].Width);
        history.Undo();
        Assert.Equal(StrokeWidthTier.Medium, history[1].Width);
        history.Undo();
        Assert.Equal(RgbColor.Red, history[0].Color);
        Assert.Equal(2, history.AppliedCount);
    }

    [Fact]
    public void RemoveAt_UndoRestoresRedoRemoves_AndPreservesOtherAnnotations()
    {
        var history = new AnnotationHistory();
        history.Add(Rect(1));
        history.Add(Rect(2));
        history.Add(Rect(3));

        Assert.True(history.RemoveAt(1));
        Assert.Equal(2, history.AppliedCount);
        Assert.Equal(4, history.UndoCount);
        Assert.Equal(Rect(1), history[0]);
        Assert.Equal(Rect(3), history[1]);

        Assert.True(history.Undo());
        Assert.Equal(3, history.AppliedCount);
        Assert.Equal(Rect(2), history[1]);

        Assert.True(history.Redo());
        Assert.Equal(2, history.AppliedCount);
        Assert.Equal(4, history.UndoCount);
        Assert.Equal(0, history.RedoCount);

        // 新操作清空重做栈
        Assert.True(history.Replace(0, Rect(9)));
        Assert.Equal(0, history.RedoCount);
    }

    [Fact]
    public void InvalidReplaceAndRemove_Throw()
    {
        var history = new AnnotationHistory();
        history.Add(Rect(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Replace(1, Rect(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Replace(-1, Rect(2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.RemoveAt(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.RemoveAt(-1));
        Assert.Throws<ArgumentNullException>(() => history.Replace(0, null!));
    }

    [Fact]
    public void SelectionMove_ClampsToMonitor_OnDragStyleDeltas()
    {
        var monitor = new PixelRect(0, 0, 1000, 800);
        var selection = new PixelRect(100, 100, 200, 150);
        Assert.Equal(new PixelRect(800, 650, 200, 150), SelectionInteraction.Move(selection, 5000, 5000, monitor));
        Assert.Equal(new PixelRect(0, 0, 200, 150), SelectionInteraction.Move(selection, -5000, -5000, monitor));
        Assert.Equal(selection, SelectionInteraction.Move(selection, 0, 0, monitor));
        // 画面内拖动保持宽高不变
        PixelRect moved = SelectionInteraction.Move(selection, 37, -25, monitor);
        Assert.Equal(new PixelRect(137, 75, 200, 150), moved);
    }

    [Fact]
    public void ToolbarV24_Has30Buttons_11Tools_AndTwoRowLayoutFitsAt1680()
    {
        Assert.Equal(30, ToolbarLayout.ButtonCount);
        ToolbarGroupSpec shapes = ToolbarLayout.MainGroups.Single(g => g.Id == ToolbarGroupId.ToolShapes);
        Assert.Equal(5, shapes.ButtonCount);
        Assert.Equal(10, shapes.LabelChars);
        Assert.Equal(1602, ToolbarLayout.EstimatedIconsOnlyWidthDip, 6);
        Assert.True(ToolbarLayout.EstimatedIconsOnlyWidthDip <= ToolbarLayout.MaxWidthFloorDip);

        ToolbarWrapResult layout = ToolbarLayout.ComputeLayout(1680, showLabels: true);
        Assert.True(layout.IsTwoRowLayout);
        Assert.Equal(2, layout.RowCount);
        Assert.Equal(112, layout.HeightDip, 6);
        Assert.Equal(1600, layout.ToolbarWidthDip, 6);
        Assert.Equal(1578, layout.InnerWidthDip, 6);
        Assert.True(layout.ToolbarWidthDip < 1680);
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolShapes));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.ToolMosaic));
        Assert.Equal(0, layout.RowOf(ToolbarGroupId.Capture));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Colors));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Widths));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.History));
        Assert.Equal(1, layout.RowOf(ToolbarGroupId.Actions));
        ToolbarGroupPlacement colors = layout.GetGroup(ToolbarGroupId.Colors);
        ToolbarGroupPlacement widths = layout.GetGroup(ToolbarGroupId.Widths);
        ToolbarGroupPlacement history = layout.GetGroup(ToolbarGroupId.History);
        ToolbarGroupPlacement actions = layout.GetGroup(ToolbarGroupId.Actions);
        // v0.24：不做 space-between 均布；左侧三组左对齐紧挨排列，操作组默认右对齐贴第二行右端（中间空白保留）。
        double gap = widths.XDip - (colors.XDip + colors.WidthDip);
        Assert.Equal(0, gap, 6);
        Assert.Equal(gap, history.XDip - (widths.XDip + widths.WidthDip), 6);
        Assert.Equal(380, actions.XDip - (history.XDip + history.WidthDip), 6);
        Assert.Equal(1298, actions.XDip, 6);
        Assert.Equal(layout.InnerWidthDip, actions.XDip + actions.WidthDip, 6);
        Assert.Equal(380, actions.XDip - (history.XDip + history.WidthDip), 6);
        // 5 色 + 自定义同行（颜色组整组 488 不拆）
        Assert.Equal(488, colors.WidthDip, 6);
        // 工具 11 个（4 子组）与捕获扩展 5 键位于第 1 行，紧挨工具组从左到右排列。
        Assert.Equal(1026, layout.GetGroup(ToolbarGroupId.Capture).XDip, 6);
        Assert.Equal(552, layout.GetGroup(ToolbarGroupId.Capture).WidthDip, 6);
        Assert.Equal(layout.RowWidthsDip[0], layout.InnerWidthDip, 6);
        Assert.Equal(layout.InnerWidthDip, actions.XDip + actions.WidthDip, 6);
    }
}
