using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Selection;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.Tests;

public class PolygonGeometryTests
{
    [Fact]
    public void GetBounds_ComputesBoundingBoxOfVertices()
    {
        var vertices = new[]
        {
            new PixelPoint(40, 20),
            new PixelPoint(10, 50),
            new PixelPoint(90, 80),
            new PixelPoint(30, 10),
        };

        PixelRect bounds = PolygonGeometry.GetBounds(vertices);

        Assert.Equal(new PixelRect(10, 10, 80, 70), bounds);
        Assert.Equal(default, PolygonGeometry.GetBounds(Array.Empty<PixelPoint>()));
    }

    [Fact]
    public void Contains_UsesRayCasting_WithBoundaryInclusive()
    {
        var square = new[]
        {
            new PixelPoint(10, 10),
            new PixelPoint(50, 10),
            new PixelPoint(50, 50),
            new PixelPoint(10, 50),
        };

        Assert.True(PolygonGeometry.Contains(square, new PixelPoint(30, 30)));
        Assert.True(PolygonGeometry.Contains(square, new PixelPoint(10, 30)));
        Assert.False(PolygonGeometry.Contains(square, new PixelPoint(9, 30)));
        Assert.False(PolygonGeometry.Contains(square, new PixelPoint(60, 30)));

        // 凹多边形（L 形）：缺口处应判为外部
        var concave = new[]
        {
            new PixelPoint(0, 0),
            new PixelPoint(40, 0),
            new PixelPoint(40, 20),
            new PixelPoint(20, 20),
            new PixelPoint(20, 40),
            new PixelPoint(0, 40),
        };
        Assert.True(PolygonGeometry.Contains(concave, new PixelPoint(10, 10)));
        Assert.True(PolygonGeometry.Contains(concave, new PixelPoint(10, 30)));
        Assert.False(PolygonGeometry.Contains(concave, new PixelPoint(30, 30)));
        Assert.False(PolygonGeometry.Contains(concave, new PixelPoint(80, 80)));
    }

    [Fact]
    public void Area_AndIsValid_RejectDegeneratePolygons()
    {
        var square = new[]
        {
            new PixelPoint(0, 0),
            new PixelPoint(10, 0),
            new PixelPoint(10, 10),
            new PixelPoint(0, 10),
        };
        Assert.Equal(100, PolygonGeometry.Area(square), 6);
        Assert.True(PolygonGeometry.IsValidPolygon(square));

        Assert.False(PolygonGeometry.IsValidPolygon(new[] { new PixelPoint(0, 0), new PixelPoint(10, 0) }));
        Assert.False(PolygonGeometry.IsValidPolygon(new[]
        {
            new PixelPoint(0, 0), new PixelPoint(5, 0), new PixelPoint(10, 0),
        }));
        Assert.Equal(0, PolygonGeometry.Area(new[] { new PixelPoint(0, 0), new PixelPoint(5, 5), new PixelPoint(10, 10) }), 6);
    }

    [Fact]
    public void AlphaMask_DiamondAndSquare_CoverExpectedPixels()
    {
        var square = new[]
        {
            new PixelPoint(0, 0),
            new PixelPoint(10, 0),
            new PixelPoint(10, 10),
            new PixelPoint(0, 10),
        };
        var squareMask = PolygonMask.BuildAlphaMask(square, new PixelRect(0, 0, 10, 10));
        Assert.Equal(100, squareMask.Length);
        Assert.All(squareMask, v => Assert.Equal(255, v));

        var diamond = new[]
        {
            new PixelPoint(5, 0),
            new PixelPoint(10, 5),
            new PixelPoint(5, 10),
            new PixelPoint(0, 5),
        };
        var bounds = PolygonGeometry.GetBounds(diamond);
        byte[] diamondMask = PolygonMask.BuildAlphaMask(diamond, bounds);
        Assert.Equal(10 * 10, diamondMask.Length);
        Assert.Equal(0, diamondMask[0]);
        Assert.Equal(255, diamondMask[4 * 10 + 4]);
        Assert.Equal(255, diamondMask[5 * 10 + 5]);
        int inside = diamondMask.Count(v => v == 255);
        Assert.InRange(inside, 45, 56);
    }

    [Fact]
    public void ApplyAlphaMask_ClearsOutsidePixels_AndKeepsInside()
    {
        // 2x2 BGRA：像素颜色（B,G,R,A）
        byte[] bgra =
        {
            10, 20, 30, 255,  // (0,0) 掩码 0
            40, 50, 60, 255,  // (1,0) 掩码 255
            70, 80, 90, 255,  // (0,1) 掩码 255
            100, 110, 120, 255, // (1,1) 掩码 0
        };
        byte[] mask = { 0, 255, 255, 0 };

        byte[] output = PolygonMask.ApplyAlphaMask(bgra, 2, 2, 2 * 4, mask);

        Assert.Equal(new byte[] { 0, 0, 0, 0 }, output.Take(4).ToArray());
        Assert.Equal(new byte[] { 40, 50, 60, 255 }, output.Skip(4).Take(4).ToArray());
        Assert.Equal(new byte[] { 70, 80, 90, 255 }, output.Skip(8).Take(4).ToArray());
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, output.Skip(12).Take(4).ToArray());
        Assert.Throws<ArgumentException>(() => PolygonMask.ApplyAlphaMask(bgra, 2, 2, 8, new byte[] { 255 }));
        Assert.Throws<ArgumentException>(() => PolygonMask.BuildAlphaMask(new[] { new PixelPoint(0, 0), new PixelPoint(1, 1) }, new PixelRect(0, 0, 4, 4)));
    }
}

public class PolygonCaptureStateTests
{
    private static readonly PixelRect Monitor = new(0, 0, 1000, 800);

    [Fact]
    public void StateMachine_AddUndoCloseAndRejectAfterClose()
    {
        var capture = new PolygonCapture();
        Assert.False(capture.IsActive);

        capture.Begin();
        Assert.True(capture.IsEditing);
        Assert.False(capture.IsClosed);
        Assert.True(capture.AddVertex(new PixelPoint(10, 10), Monitor));
        Assert.False(capture.AddVertex(new PixelPoint(10, 10), Monitor)); // 重复点忽略
        Assert.True(capture.AddVertex(new PixelPoint(200, 10), Monitor));
        Assert.False(capture.CanClose);
        Assert.False(capture.TryClose(out _));

        // 越界点夹紧到显示器内
        Assert.True(capture.AddVertex(new PixelPoint(1500, -20), Monitor));
        Assert.Equal(new PixelPoint(1000, 0), capture.Vertices[2]);
        Assert.True(capture.UndoLastVertex());
        Assert.Equal(2, capture.VertexCount);
        Assert.False(capture.CanClose);
        Assert.True(capture.UndoLastVertex());
        Assert.Equal(1, capture.VertexCount);
        Assert.True(capture.UndoLastVertex());
        Assert.Equal(0, capture.VertexCount);
        Assert.False(capture.UndoLastVertex());

        Assert.True(capture.AddVertex(new PixelPoint(100, 100), Monitor));
        Assert.True(capture.AddVertex(new PixelPoint(200, 100), Monitor));
        Assert.True(capture.AddVertex(new PixelPoint(200, 200), Monitor));
        Assert.True(capture.CanClose);
        Assert.True(capture.TryClose(out PixelRect bounds));
        Assert.True(capture.IsClosed);
        Assert.False(capture.IsEditing);
        Assert.Equal(new PixelRect(100, 100, 100, 100), bounds);
        Assert.False(capture.AddVertex(new PixelPoint(0, 0), Monitor));
        Assert.False(capture.UndoLastVertex());
        Assert.False(capture.TryClose(out _));
    }

    [Fact]
    public void Close_RejectsCollinearVertices()
    {
        var capture = new PolygonCapture();
        capture.Begin();
        capture.AddVertex(new PixelPoint(0, 0), Monitor);
        capture.AddVertex(new PixelPoint(50, 50), Monitor);
        capture.AddVertex(new PixelPoint(100, 100), Monitor);
        Assert.False(capture.CanClose);
        Assert.False(capture.TryClose(out _));
        Assert.True(capture.IsEditing);
    }

    [Fact]
    public void ClosedPolygon_SupportsVertexMoveTranslateAndHitTest()
    {
        var capture = new PolygonCapture();
        capture.Begin();
        capture.AddVertex(new PixelPoint(10, 10), Monitor);
        capture.AddVertex(new PixelPoint(110, 10), Monitor);
        capture.AddVertex(new PixelPoint(60, 90), Monitor);
        Assert.True(capture.TryClose(out _));

        Assert.Equal(1, capture.HitTestVertex(new PixelPoint(112, 12), tolerancePx: 4));
        Assert.Equal(-1, capture.HitTestVertex(new PixelPoint(60, 60), tolerancePx: 4));
        Assert.True(capture.MoveVertex(0, new PixelPoint(-50, 20), Monitor));
        Assert.Equal(new PixelPoint(0, 20), capture.Vertices[0]);
        Assert.False(capture.MoveVertex(99, new PixelPoint(1, 1), Monitor));

        PixelRect moved = capture.Translate(-1000, 1000, Monitor);
        Assert.Equal(0, moved.Left);
        Assert.Equal(800, moved.Bottom);
        Assert.True(capture.Vertices.All(p => p.X >= 0 && p.X <= 1000 && p.Y >= 0 && p.Y <= 800));

        capture.Cancel();
        Assert.False(capture.IsActive);
        Assert.Empty(capture.Vertices);
        Assert.Equal(default, capture.Bounds);
    }
}

public class V08AnnotationModelTests
{
    [Fact]
    public void NewToolKinds_AndRecords_HaveExpectedProperties()
    {
        var line = new LineAnnotation(new PixelPoint(1, 2), new PixelPoint(30, 40)) { Color = RgbColor.Blue, Width = StrokeWidthTier.Thick };
        var highlighter = new HighlighterAnnotation(new[] { new PixelPoint(1, 2), new PixelPoint(3, 4) }) { Color = RgbColor.Yellow };
        var counter = new CounterAnnotation(new PixelPoint(20, 30), 2) { Color = RgbColor.Green };
        var region = new RegionMosaicAnnotation(new PixelPoint(10, 10), new PixelPoint(50, 40)) { Color = RgbColor.Red };

        Assert.Equal(ToolKind.Line, line.Tool);
        Assert.Equal(ToolKind.Highlighter, highlighter.Tool);
        Assert.Equal(ToolKind.Counter, counter.Tool);
        Assert.Equal(ToolKind.RegionMosaic, region.Tool);
        Assert.Equal(AnnotationMetrics.MosaicBlockPx, region.BlockSize);
        Assert.Equal(10, region.BlockSize);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegionMosaicAnnotation(new PixelPoint(0, 0), new PixelPoint(1, 1), 0));
    }

    [Fact]
    public void Metrics_HighlighterWiderThanPen_AndSemiTransparent()
    {
        Assert.InRange(AnnotationMetrics.HighlighterOpacity, 0.35, 0.45);
        foreach (StrokeWidthTier tier in Enum.GetValues<StrokeWidthTier>())
        {
            double pen = AnnotationMetrics.GetStrokeDip(tier);
            double highlighter = AnnotationMetrics.GetHighlighterStrokeDip(tier);
            Assert.True(highlighter > pen, $"{tier}: {highlighter} <= {pen}");
        }

        Assert.Equal(AnnotationMetrics.MediumDip, AnnotationMetrics.GetHighlighterStrokeDip(StrokeWidthTier.Thin));
        Assert.Equal(AnnotationMetrics.ThickDip, AnnotationMetrics.GetHighlighterStrokeDip(StrokeWidthTier.Medium));
        Assert.Equal(AnnotationMetrics.HighlighterThickDip, AnnotationMetrics.GetHighlighterStrokeDip(StrokeWidthTier.Thick));
        Assert.True(AnnotationMetrics.CounterRadiusDip > 10);
        Assert.True(AnnotationMetrics.CounterFontDip > 10);
    }

    [Fact]
    public void CounterNumbering_StartsAtOne_IncrementsAndReusesAfterUndo()
    {
        var history = new AnnotationHistory();
        Assert.Equal(1, CounterNumbering.Next(history.Snapshot()));

        history.Add(new CounterAnnotation(new PixelPoint(1, 1), CounterNumbering.Next(history.Snapshot())));
        history.Add(new CounterAnnotation(new PixelPoint(2, 2), CounterNumbering.Next(history.Snapshot())));
        history.Add(new CounterAnnotation(new PixelPoint(3, 3), CounterNumbering.Next(history.Snapshot())));
        Assert.Equal(new[] { 1, 2, 3 }, history.Snapshot().OfType<CounterAnnotation>().Select(c => c.Number).ToArray());
        Assert.Equal(4, CounterNumbering.Next(history.Snapshot()));

        history.Undo();
        Assert.Equal(3, CounterNumbering.Next(history.Snapshot()));
        history.Add(new CounterAnnotation(new PixelPoint(4, 4), CounterNumbering.Next(history.Snapshot())));
        Assert.Equal(3, ((CounterAnnotation)history.LastApplied!).Number);

        var mixed = new Annotation[]
        {
            new RectangleAnnotation(new PixelPoint(0, 0), new PixelPoint(5, 5)),
            new CounterAnnotation(new PixelPoint(1, 1), 7),
            new CounterAnnotation(new PixelPoint(2, 2), 4),
        };
        Assert.Equal(8, CounterNumbering.Next(mixed));
    }
}

public class V08SettingsMigrationTests
{
    [Fact]
    public void Defaults_SchemaVersion2_AndToolbarLabelsTrue()
    {
        AppSettings defaults = AppSettings.Default;
        Assert.Equal(2, AppSettings.CurrentSettingsVersion);
        Assert.Equal(2, defaults.SettingsVersion);
        Assert.True(defaults.ToolbarLabels);

        string json = SettingsCodec.Serialize(defaults);
        Assert.Contains("\"settingsVersion\": 2", json);
        Assert.Contains("\"toolbarLabels\": true", json);
        SettingsParseResult parsed = SettingsCodec.Parse(json);
        Assert.Empty(parsed.Warnings);
        Assert.Equal(defaults, parsed.Settings);
    }

    [Fact]
    public void LegacyV07File_WithoutSettingsVersion_MigratesToolbarLabelsToTrue_AndKeepsOtherFields()
    {
        const string legacy = """
        {
          "hotkey": "Alt+A",
          "saveDirectory": "D:\\Shots",
          "autostart": true,
          "magnifier": false,
          "snap": false,
          "snapThresholdPx": 12,
          "toolbarLabels": false,
          "uiFont": "楷体"
        }
        """;

        SettingsParseResult result = SettingsCodec.Parse(legacy);

        Assert.Empty(result.Warnings);
        Assert.True(result.Settings.ToolbarLabels);
        Assert.Equal(2, result.Settings.SettingsVersion);
        Assert.Equal("Alt+A", result.Settings.Hotkey);
        Assert.Equal("D:\\Shots", result.Settings.SaveDirectory);
        Assert.True(result.Settings.Autostart);
        Assert.False(result.Settings.Magnifier);
        Assert.False(result.Settings.Snap);
        Assert.Equal(12, result.Settings.SnapThresholdPx);
        Assert.Equal("楷体", result.Settings.UiFont);

        string saved = SettingsCodec.Serialize(result.Settings);
        Assert.Contains("\"settingsVersion\": 2", saved);
        Assert.Contains("\"toolbarLabels\": true", saved);
    }

    [Theory]
    [InlineData("""{ "hotkey": "Alt+A" }""")]
    [InlineData("""{ "hotkey": "Alt+A", "toolbarLabels": false }""")]
    [InlineData("""{ "settingsVersion": 1, "toolbarLabels": false, "uiFont": "等线" }""")]
    public void LegacySchemas_MigrateToolbarLabelsToTrue(string json)
    {
        SettingsParseResult result = SettingsCodec.Parse(json);
        Assert.True(result.Settings.ToolbarLabels);
        Assert.Equal(2, result.Settings.SettingsVersion);
    }

    [Fact]
    public void CurrentSchema_RespectsExplicitToolbarLabelsFalse()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "settingsVersion": 2, "toolbarLabels": false, "uiFont": "等线" }""");
        Assert.Empty(result.Warnings);
        Assert.False(result.Settings.ToolbarLabels);
        Assert.Equal(2, result.Settings.SettingsVersion);
    }

    [Fact]
    public void InvalidSettingsVersion_WarnsAndMigrates()
    {
        SettingsParseResult result = SettingsCodec.Parse("""{ "settingsVersion": "two", "toolbarLabels": false }""");
        Assert.True(result.Settings.ToolbarLabels);
        Assert.Equal(2, result.Settings.SettingsVersion);
        Assert.Contains(result.Warnings, w => w.Contains("settingsVersion", StringComparison.Ordinal));
    }
}

public class V08ExportAndRenderingTests
{
    [Fact]
    public void Compose_PolygonSelection_LeavesOutsideTransparent_AndClipsAnnotations()
    {
        StaRunner.Run(() =>
        {
            const int srcW = 120, srcH = 120;
            BitmapSource source = TestPixels.MakeSource(srcW, srcH, (x, y) => ((byte)((x * 5 + y * 3) % 256), (byte)((x * 2 + y * 7) % 256), (byte)((x + y * 4) % 256)));
            byte[] src = TestPixels.ReadBgra(source);
            var diamond = new[]
            {
                new PixelPoint(60, 20),
                new PixelPoint(100, 60),
                new PixelPoint(60, 100),
                new PixelPoint(20, 60),
            };
            PixelRect selection = PolygonGeometry.GetBounds(diamond); // (20,20,80,80)
            Assert.Equal(new PixelRect(20, 20, 80, 80), selection);

            Annotation[] annotations =
            {
                // 位于外接矩形内、但位于菱形外（左上角），必须被裁掉
                new RectangleAnnotation(new PixelPoint(23, 23), new PixelPoint(35, 35)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thick },
                // 位于菱形内部
                new RectangleAnnotation(new PixelPoint(48, 48), new PixelPoint(72, 72)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thick },
            };

            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, srcW, srcH), selection, annotations, 1.0, null, diamond);

            Assert.Equal(80, output.PixelWidth);
            Assert.Equal(80, output.PixelHeight);
            byte[] dst = TestPixels.ReadBgra(output);

            // 外接矩形四角（菱形外）透明
            foreach ((int x, int y) in new[] { (0, 0), (79, 0), (0, 79), (79, 79), (2, 2) })
            {
                var px = TestPixels.At(dst, 80, x, y);
                Assert.Equal((byte)0, px.A);
                Assert.Equal((byte)0, px.R);
                Assert.Equal((byte)0, px.G);
                Assert.Equal((byte)0, px.B);
            }

            // 菱形中心不透明且与源图对应像素一致（未被内部矩形覆盖的中心之外选点，例如 (60, 60) global -> (40,40) local 中心可能被矩形框内部白色背景？矩形只描边，中心未被描边；取 (40,36) global(60,56) 离边框远）
            var center = TestPixels.At(dst, 80, 40, 35);
            Assert.Equal((byte)255, center.A);
            var expected = TestPixels.At(src, srcW, 60, 55);
            Assert.Equal((expected.B, expected.G, expected.R), (center.B, center.G, center.R));

            int outsideRegionNonTransparent = 0;
            for (int y = 0; y < 14; y++)
            {
                for (int x = 0; x < 14; x++)
                {
                    if (TestPixels.At(dst, 80, x, y).A != 0)
                    {
                        outsideRegionNonTransparent++;
                    }
                }
            }

            Assert.Equal(0, outsideRegionNonTransparent);
            int red = TestPixels.CountPixels(dst, 80, 80, (_, _, r, g, b) => r > 150 && r - Math.Max(g, b) > 60 && TestPixels.At(dst, 80, 0, 0).A == 0);
            Assert.True(red > 30, $"多边形内红色标注像素过少：{red}");
            int alphaZero = 0;
            for (int i = 0; i < 80 * 80; i++)
            {
                if (dst[i * 4 + 3] == 0)
                {
                    alphaZero++;
                }
            }

            Assert.True(alphaZero > 1500, $"透明像素过少：{alphaZero}");
        });
    }

    [Fact]
    public void Compose_PolygonTriangle_TransparentOutside_AndOpaqueInside()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(60, 60);
            var triangle = new[]
            {
                new PixelPoint(10, 10),
                new PixelPoint(50, 10),
                new PixelPoint(10, 50),
            };
            PixelRect selection = PolygonGeometry.GetBounds(triangle); // (10,10,40,40)
            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, 60, 60), selection, Array.Empty<Annotation>(), 1.0, null, triangle);
            byte[] dst = TestPixels.ReadBgra(output);
            Assert.Equal(new PixelRect(10, 10, 40, 40).Width, output.PixelWidth);
            Assert.Equal(40, output.PixelHeight);
            // 局部 (2,2) 全局 (12,12) 在三角形内；局部 (37,37) 全局 (47,47) 在外
            Assert.Equal((byte)255, TestPixels.At(dst, 40, 2, 2).A);
            Assert.Equal((byte)0, TestPixels.At(dst, 40, 37, 37).A);
            // 局部 (10,10) 全局 (20,20) x+y=40 <= 60 在斜边内侧（三角形顶点 (10,10),(50,10),(10,50)，斜边 x+y=60）
            Assert.Equal((byte)255, TestPixels.At(dst, 40, 10, 10).A);
            // 局部 (30,30) 全局 (40,40) x+y=80 > 60 在外
            Assert.Equal((byte)0, TestPixels.At(dst, 40, 30, 30).A);
        });
    }

    [Fact]
    public void Compose_LineHighlighterAndCounter_RenderWithoutExceptions()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(200, 160);
            var selection = new PixelRect(20, 20, 160, 120);
            Annotation[] annotations =
            {
                new LineAnnotation(new PixelPoint(30, 30), new PixelPoint(80, 80)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thick },
                new HighlighterAnnotation(new[] { new PixelPoint(40, 100), new PixelPoint(120, 100) }) { Color = RgbColor.Blue, Width = StrokeWidthTier.Medium },
                new CounterAnnotation(new PixelPoint(140, 50), 1) { Color = RgbColor.Green },
            };

            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, 200, 160), selection, annotations, 1.0);
            byte[] pixels = TestPixels.ReadBgra(output);

            int lineRed = TestPixels.CountPixels(pixels, 160, 120, (_, _, r, g, b) => r > 180 && g < 120 && b < 120);
            int highlightBlue = TestPixels.CountPixels(pixels, 160, 120, (_, _, r, g, b) => b > 200 && r is > 100 and < 220 && g > 150);
            int counterGreen = TestPixels.CountPixels(pixels, 160, 120, (_, _, r, g, b) => g > 130 && g - Math.Max(r, b) > 40);
            Assert.True(lineRed > 30, $"直线红色像素过少：{lineRed}");
            Assert.True(highlightBlue > 100, $"高亮蓝色像素过少：{highlightBlue}");
            Assert.True(counterGreen > 100, $"序号绿色像素过少：{counterGreen}");

            // 高亮笔宽度应比同档位画笔粗（Medium 画笔 5 DIP，高亮 Medium→Thick 8 DIP；100px 笔迹约 8px 高）
            int highlightColumnRows = 0;
            for (int y = 55; y < 115; y++) // 全局 y 75..135 => 局部 y 55..115; 笔迹全局 y=100 => 局部 80
            {
                var px = TestPixels.At(pixels, 160, 90, y);
                if (px.B > 200 && px.R is > 100 and < 220)
                {
                    highlightColumnRows++;
                }
            }

            Assert.InRange(highlightColumnRows, 5, 12);
        });
    }

    [Fact]
    public void Compose_RegionMosaic_PixelatesExactRectangle_WithSharedPipeline()
    {
        StaRunner.Run(() =>
        {
            const int size = 60;
            BitmapSource source = TestPixels.MakeSource(size, size, (x, y) =>
                ((byte)((x * 9 + y * 4) % 256), (byte)((x * 2 + y * 11) % 256), (byte)((x * 7 + y * 3) % 256)));
            byte[] src = TestPixels.ReadBgra(source);
            Func<int, BitmapSource> provider = TestPixels.ProviderFromSource(source);
            BitmapSource pixelated = provider(10);
            byte[] pix = TestPixels.ReadBgra(pixelated);

            var annotation = new RegionMosaicAnnotation(new PixelPoint(10, 10), new PixelPoint(30, 30)) { Color = RgbColor.Red, Width = StrokeWidthTier.Medium };
            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, size, size), new PixelRect(0, 0, size, size), new Annotation[] { annotation }, 1.0, provider);
            byte[] dst = TestPixels.ReadBgra(output);

            // 区域内像素应与整帧像素化结果一致（块对齐全局坐标 0、10、20...）
            for (int y = 10; y < 30; y++)
            {
                for (int x = 10; x < 30; x++)
                {
                    var actual = TestPixels.At(dst, size, x, y);
                    var expected = TestPixels.At(pix, size, x, y);
                    Assert.Equal((expected.B, expected.G, expected.R, (byte)255), (actual.B, actual.G, actual.R, actual.A));
                    if (x is 10 or 15 or 25)
                    {
                        var original = TestPixels.At(src, size, x, y);
                        Assert.NotEqual((original.B, original.G, original.R), (actual.B, actual.G, actual.R));
                    }
                }
            }

            // 区域外保持原图
            foreach ((int x, int y) in new[] { (2, 2), (9, 15), (30, 30), (45, 45), (59, 59) })
            {
                var actual = TestPixels.At(dst, size, x, y);
                var original = TestPixels.At(src, size, x, y);
                Assert.Equal((original.B, original.G, original.R, original.A), (actual.B, actual.G, actual.R, actual.A));
            }

            // 同块内像素完全一致（10×10 块）
            Assert.Equal(TestPixels.At(dst, size, 10, 10), TestPixels.At(dst, size, 19, 19));
        });
    }

    [Fact]
    public void Compose_RegionMosaicAndBrushMosaic_CanCoexist()
    {
        StaRunner.Run(() =>
        {
            const int size = 80;
            BitmapSource source = TestPixels.MakeSource(size, size, (x, y) => ((byte)((x * 13 + y * 5) % 256), (byte)((x * 3 + y * 17) % 256), (byte)((x * 7 + y * 2) % 256)));
            Func<int, BitmapSource> provider = TestPixels.ProviderFromSource(source);
            Annotation[] annotations =
            {
                new MosaicAnnotation(new[] { new PixelPoint(10, 10), new PixelPoint(25, 10) }) { Color = RgbColor.Red, Width = StrokeWidthTier.Medium },
                new RegionMosaicAnnotation(new PixelPoint(40, 40), new PixelPoint(70, 60)) { Color = RgbColor.Red, Width = StrokeWidthTier.Medium },
            };
            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, size, size), new PixelRect(0, 0, size, size), annotations, 1.0, provider);
            byte[] dst = TestPixels.ReadBgra(output);
            byte[] pix = TestPixels.ReadBgra(provider(10));
            Assert.Equal(TestPixels.At(pix, size, 50, 50), TestPixels.At(dst, size, 50, 50));
            Assert.Equal(TestPixels.At(pix, size, 15, 10), TestPixels.At(dst, size, 15, 10));
            var sourcePixel = TestPixels.At(TestPixels.ReadBgra(source), size, 75, 75);
            Assert.Equal(sourcePixel, TestPixels.At(dst, size, 75, 75));
        });
    }
}
