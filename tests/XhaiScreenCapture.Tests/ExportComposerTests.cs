using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Tests;

/// <summary>WPF 图像 API 需要在 STA 线程运行；xUnit 默认线程是 MTA，这里用独立 STA 线程包一层。</summary>
internal static class StaRunner
{
    public static void Run(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            ExceptionDispatchInfo.Capture(captured).Throw();
        }
    }
}

internal static class TestPixels
{
    public static BitmapSource MakeSource(int width, int height, Func<int, int, (byte R, byte G, byte B)> color)
    {
        var buffer = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var (r, g, b) = color(x, y);
                int i = (y * width + x) * 4;
                buffer[i] = b;
                buffer[i + 1] = g;
                buffer[i + 2] = r;
                buffer[i + 3] = 255;
            }
        }

        BitmapSource source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, buffer, width * 4);
        source.Freeze();
        return source;
    }

    public static BitmapSource MakeWhite(int width, int height) => MakeSource(width, height, (_, _) => (255, 255, 255));

    public static byte[] ReadBgra(BitmapSource source)
    {
        BitmapSource converted = source.Format == PixelFormats.Bgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        var buffer = new byte[converted.PixelWidth * converted.PixelHeight * 4];
        converted.CopyPixels(buffer, converted.PixelWidth * 4, 0);
        return buffer;
    }

    public static (byte B, byte G, byte R, byte A) At(byte[] bgra, int width, int x, int y)
    {
        int i = (y * width + x) * 4;
        return (bgra[i], bgra[i + 1], bgra[i + 2], bgra[i + 3]);
    }

    public static Func<int, BitmapSource> ProviderFromSource(BitmapSource source)
    {
        byte[] sourceBytes = ReadBgra(source);
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        var cache = new Dictionary<int, BitmapSource>();

        return blockSize =>
        {
            if (!cache.TryGetValue(blockSize, out BitmapSource? bitmap))
            {
                byte[] pixels = MosaicPixelator.Pixelate(sourceBytes, width, height, width * 4, blockSize);
                bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, pixels, width * 4);
                bitmap.Freeze();
                cache[blockSize] = bitmap;
            }

            return bitmap;
        };
    }

    public static int CountPixels(byte[] bgra, int width, int height, Func<int, int, int, int, int, bool> predicate)
    {
        int count = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var (b, g, r, a) = At(bgra, width, x, y);
                if (predicate(x, y, r, g, b))
                {
                    count++;
                }
            }
        }

        return count;
    }
}

public class ExportComposerTests
{
    [Fact]
    public void Compose_WithoutAnnotations_CropsExactPhysicalPixels()
    {
        StaRunner.Run(() =>
        {
            const int srcW = 240, srcH = 160;
            BitmapSource source = TestPixels.MakeSource(srcW, srcH, (x, y) => ((byte)((x * 3 + y * 5) % 256), (byte)((x + y * 7) % 256), (byte)((x * 2 + y) % 256)));
            byte[] src = TestPixels.ReadBgra(source);
            var selection = new PixelRect(40, 20, 100, 80);

            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, srcW, srcH), selection, Array.Empty<Annotation>(), renderScale: 1.0);

            Assert.Equal(100, output.PixelWidth);
            Assert.Equal(80, output.PixelHeight);
            Assert.Equal(96, output.DpiX, 6);
            Assert.Equal(96, output.DpiY, 6);

            byte[] dst = TestPixels.ReadBgra(output);
            for (int y = 0; y < 80; y++)
            {
                for (int x = 0; x < 100; x++)
                {
                    var expected = TestPixels.At(src, srcW, x + 40, y + 20);
                    var actual = TestPixels.At(dst, 100, x, y);
                    Assert.Equal(expected, actual);
                    Assert.Equal((byte)255, actual.A);
                }
            }
        });
    }

    [Fact]
    public void Compose_AllDrawingTools_RenderInsideSelection()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(200, 160);
            var selection = new PixelRect(20, 20, 160, 120);
            Annotation[] annotations =
            {
                new RectangleAnnotation(new PixelPoint(30, 30), new PixelPoint(90, 70)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thick },
                new EllipseAnnotation(new PixelPoint(110, 30), new PixelPoint(170, 70)) { Color = RgbColor.Yellow, Width = StrokeWidthTier.Thick },
                new ArrowAnnotation(new PixelPoint(30, 95), new PixelPoint(85, 128)) { Color = RgbColor.Green, Width = StrokeWidthTier.Medium },
                new FreehandAnnotation(new[] { new PixelPoint(100, 100), new PixelPoint(115, 88), new PixelPoint(130, 112), new PixelPoint(150, 95) }) { Color = RgbColor.Blue, Width = StrokeWidthTier.Thin },
                new RectangleAnnotation(new PixelPoint(0, 0), new PixelPoint(8, 8)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thick }, // 完全在选区外，应被裁掉
            };

            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, 200, 160), selection, annotations, renderScale: 1.0);

            Assert.Equal(160, output.PixelWidth);
            Assert.Equal(120, output.PixelHeight);
            byte[] pixels = TestPixels.ReadBgra(output);

            // 选区外的红色矩形不能影响输出左上角（取远离所有标注的 4×4 区域）。
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    Assert.Equal(((byte)255, (byte)255, (byte)255, (byte)255), TestPixels.At(pixels, 160, x, y));
                }
            }

            int red = TestPixels.CountPixels(pixels, 160, 120, (_, _, r, g, b) => r - Math.Max(g, b) > 80);
            int yellow = TestPixels.CountPixels(pixels, 160, 120, (_, _, r, g, b) => r > 200 && g > 150 && b < 120);
            int green = TestPixels.CountPixels(pixels, 160, 120, (_, _, r, g, b) => g - Math.Max(r, b) > 40);
            int blue = TestPixels.CountPixels(pixels, 160, 120, (_, _, r, g, b) => b - Math.Max(r, g) > 60);

            Assert.True(red > 80, $"红色矩形像素过少：{red}");
            Assert.True(yellow > 80, $"黄色椭圆像素过少：{yellow}");
            Assert.True(green > 30, $"绿色箭头像素过少：{green}");
            Assert.True(blue > 25, $"蓝色画笔像素过少：{blue}");
        });
    }

    [Fact]
    public void Compose_AnnotationFullyOutsideSelection_IsClippedWithoutChangingOutput()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeSource(160, 120, (x, y) => ((byte)(x), (byte)(y), (byte)(x + y)));
            var selection = new PixelRect(50, 40, 80, 60);
            var outside = new RectangleAnnotation(new PixelPoint(0, 0), new PixelPoint(45, 35)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thick };

            BitmapSource baseline = ExportComposer.Compose(source, new PixelRect(0, 0, 160, 120), selection, Array.Empty<Annotation>(), 1.0);
            BitmapSource withOutside = ExportComposer.Compose(source, new PixelRect(0, 0, 160, 120), selection, new Annotation[] { outside }, 1.0);

            Assert.Equal(80, withOutside.PixelWidth);
            Assert.Equal(60, withOutside.PixelHeight);
            Assert.Equal(TestPixels.ReadBgra(baseline), TestPixels.ReadBgra(withOutside));
        });
    }

    [Fact]
    public void Compose_AnnotationCrossingSelectionEdge_IsCroppedToSelection()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(240, 160);
            var selection = new PixelRect(50, 40, 80, 60); // 全局 x∈[50,130)，y∈[40,100)
            var straddling = new RectangleAnnotation(new PixelPoint(90, 60), new PixelPoint(200, 150)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thick };

            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, 240, 160), selection, new Annotation[] { straddling }, 1.0);

            Assert.Equal(80, output.PixelWidth);
            Assert.Equal(60, output.PixelHeight);
            byte[] pixels = TestPixels.ReadBgra(output);

            // 输出坐标系中原点为全局 (50,40)：矩形左边 x=90 → 输出 x=40；上边 y=60 → 输出 y=20。
            int redOnLeftEdge = TestPixels.CountPixels(pixels, 80, 60, (x, y, r, g, b) => Math.Abs(x - 40) <= 4 && y >= 18 && y <= 59 && r - Math.Max(g, b) > 80);
            int redOnTopEdge = TestPixels.CountPixels(pixels, 80, 60, (x, y, r, g, b) => Math.Abs(y - 20) <= 4 && x >= 38 && x <= 76 && r - Math.Max(g, b) > 80);
            int redNearLeftBottom = TestPixels.CountPixels(pixels, 80, 60, (x, y, r, g, b) => x < 30 && y > 30 && r - Math.Max(g, b) > 80);

            Assert.True(redOnLeftEdge > 15, $"选区边缘处的矩形左边缺失：{redOnLeftEdge}");
            Assert.True(redOnTopEdge > 20, $"选区边缘处的矩形上边缺失：{redOnTopEdge}");
            Assert.Equal(0, redNearLeftBottom);
        });
    }

    [Fact]
    public void Compose_Mosaic_AlignsPixelationToFrozenImageUnderSelectionOffset()
    {
        StaRunner.Run(() =>
        {
            const int width = 200, height = 100;
            BitmapSource source = TestPixels.MakeSource(width, height, (x, y) => ((byte)((x * 2) % 256), (byte)((y * 3) % 256), 40));
            var selection = new PixelRect(30, 10, 140, 80);
            var mosaic = new MosaicAnnotation(new[] { new PixelPoint(50, 50), new PixelPoint(150, 50) })
            {
                Color = RgbColor.Red,
                Width = StrokeWidthTier.Medium,
            };

            BitmapSource output = ExportComposer.Compose(
                source,
                new PixelRect(0, 0, width, height),
                selection,
                new Annotation[] { mosaic },
                1.0,
                TestPixels.ProviderFromSource(source));

            Assert.Equal(140, output.PixelWidth);
            Assert.Equal(80, output.PixelHeight);
            byte[] pixels = TestPixels.ReadBgra(output);

            // 输出 (outX,outY) 对应全局 (outX+30, outY+10)。
            // 马赛克笔刷沿 y=50 从 x=50 到 150，块大小 10。
            // 全局 x∈[40,50) 是块 40..49，y∈[50,60) 是块 50..59：
            // 块内平均 R = (80+82+...+98)/10 = 89，G = (150+153+...+177)/10 = 163，B = 40。
            var inBlockA1 = TestPixels.At(pixels, 140, 45 - 30, 50 - 10);
            var inBlockA2 = TestPixels.At(pixels, 140, 48 - 30, 50 - 10);
            var inBlockB = TestPixels.At(pixels, 140, 50 - 30, 50 - 10);
            var outsideBrush = TestPixels.At(pixels, 140, 45 - 30, 20 - 10);

            Assert.Equal(((byte)40, (byte)163, (byte)89, (byte)255), inBlockA1);
            Assert.Equal(inBlockA1, inBlockA2);
            Assert.Equal(((byte)40, (byte)163, (byte)109, (byte)255), inBlockB);

            // 笔刷之外保持冻结原图像素：全局 (45,20) → R=90, G=60, B=40。
            Assert.Equal(((byte)40, (byte)60, (byte)90, (byte)255), outsideBrush);
        });
    }

    [Fact]
    public void Compose_Mosaic_DoesNotOverwriteOutsideSelection()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeSource(160, 120, (x, y) => ((byte)(x * 4 % 256), (byte)(y * 2 % 256), (byte)200));
            var selection = new PixelRect(40, 30, 80, 60);
            // 笔刷从选区内延伸到选区外（右下方向）。
            var mosaic = new MosaicAnnotation(new[] { new PixelPoint(80, 60), new PixelPoint(220, 180) }, blockSize: 10);

            BitmapSource output = ExportComposer.Compose(
                source,
                new PixelRect(0, 0, 160, 120),
                selection,
                new Annotation[] { mosaic },
                1.0,
                TestPixels.ProviderFromSource(source));

            Assert.Equal(80, output.PixelWidth);
            Assert.Equal(60, output.PixelHeight);
            byte[] pixels = TestPixels.ReadBgra(output);

            // 选区左上角远离笔刷，保持原图；选区右下角靠近笔刷，被像素化。
            var untouched = TestPixels.At(pixels, 80, 2, 2);
            Assert.Equal(((byte)200, (byte)64, (byte)168, (byte)255), untouched); // 全局 (42,32): B=200,G=64,R=168

            var pixelatedCount = TestPixels.CountPixels(pixels, 80, 60, (_, _, r, g, b) => b != 200 || r != ((g / 2) * 4 % 256));
            Assert.True(pixelatedCount > 20, $"选区内的马赛克像素过少：{pixelatedCount}");
        });
    }

    [Fact]
    public void Compose_Text_RendersChineseAndLatinGlyphsInColor()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(280, 100);
            var selection = new PixelRect(0, 0, 280, 100);
            var text = new TextAnnotation(new PixelPoint(12, 20), "截图 Text 123") { Color = RgbColor.Blue, Width = StrokeWidthTier.Medium };

            BitmapSource output = ExportComposer.Compose(source, new PixelRect(0, 0, 280, 100), selection, new Annotation[] { text }, 1.0);
            byte[] pixels = TestPixels.ReadBgra(output);

            int blue = TestPixels.CountPixels(pixels, 280, 100, (x, y, r, g, b) => b - Math.Max(r, g) > 50 && y < 80);
            int below = TestPixels.CountPixels(pixels, 280, 100, (_, y, r, g, b) => y >= 80 && b - Math.Max(r, g) > 50);

            Assert.True(blue > 150, $"文字蓝色像素过少：{blue}");
            Assert.Equal(0, below);
        });
    }

    [Fact]
    public void Compose_HighDpi_KeepsOutputSizeAndThickensStrokes()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(160, 100);
            var selection = new PixelRect(0, 0, 160, 100);
            var rect = new RectangleAnnotation(new PixelPoint(20, 20), new PixelPoint(140, 80)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thin };

            BitmapSource normal = ExportComposer.Compose(source, new PixelRect(0, 0, 160, 100), selection, new Annotation[] { rect }, 1.0);
            BitmapSource hidpi = ExportComposer.Compose(source, new PixelRect(0, 0, 160, 100), selection, new Annotation[] { rect }, 1.5);

            Assert.Equal(160, normal.PixelWidth);
            Assert.Equal(100, normal.PixelHeight);
            Assert.Equal(160, hidpi.PixelWidth);
            Assert.Equal(100, hidpi.PixelHeight);

            byte[] normalPixels = TestPixels.ReadBgra(normal);
            byte[] hidpiPixels = TestPixels.ReadBgra(hidpi);

            // 在 x=80 这一列统计顶部边框附近带红色成分的像素数与总红色覆盖量
            // （1.0 → 3px 线宽；1.5 → 4.5px 线宽；阈值放低以计入抗锯齿边缘）。
            int countNormal = TestPixels.CountPixels(normalPixels, 160, 100, (x, y, r, g, b) => x == 80 && y >= 10 && y <= 35 && r - Math.Max(g, b) > 20);
            int countHidpi = TestPixels.CountPixels(hidpiPixels, 160, 100, (x, y, r, g, b) => x == 80 && y >= 10 && y <= 35 && r - Math.Max(g, b) > 20);
            int coverageNormal = ColumnRedCoverage(normalPixels, 160, 80, 10, 35);
            int coverageHidpi = ColumnRedCoverage(hidpiPixels, 160, 80, 10, 35);

            Assert.True(countNormal >= 2, $"100% 线宽过细：{countNormal}");
            Assert.True(countHidpi > countNormal, $"150% 线宽未变粗：{countHidpi} vs {countNormal}");
            Assert.True(coverageHidpi > coverageNormal, $"150% 线宽覆盖量未增加：{coverageHidpi} vs {coverageNormal}");
        });
    }

    private static int ColumnRedCoverage(byte[] bgra, int width, int x, int yFrom, int yTo)
    {
        int sum = 0;
        for (int y = yFrom; y <= yTo; y++)
        {
            var (_, g, r, _) = TestPixels.At(bgra, width, x, y);
            sum += Math.Max(0, r - g); // 红色在白色/深色阴影上的覆盖量近似正比于 R-G
        }

        return sum;
    }

    [Fact]
    public void Compose_RejectsInvalidInputs()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeWhite(100, 100);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ExportComposer.Compose(source, new PixelRect(0, 0, 100, 100), new PixelRect(10, 10, 0, 20), Array.Empty<Annotation>(), 1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ExportComposer.Compose(source, new PixelRect(0, 0, 100, 100), new PixelRect(80, 80, 50, 50), Array.Empty<Annotation>(), 1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ExportComposer.Compose(source, new PixelRect(0, 0, 100, 100), new PixelRect(10, 10, 20, 20), Array.Empty<Annotation>(), 0));
        });
    }

    [Fact]
    public void PngWriter_SavesPngWithExactSelectionDimensionsAndPixels()
    {
        StaRunner.Run(() =>
        {
            BitmapSource source = TestPixels.MakeSource(180, 120, (x, y) => ((byte)(x % 256), (byte)(y % 256), (byte)((x + y) % 256)));
            var selection = new PixelRect(30, 20, 100, 80);
            var rect = new RectangleAnnotation(new PixelPoint(40, 30), new PixelPoint(110, 80)) { Color = RgbColor.Red, Width = StrokeWidthTier.Medium };
            BitmapSource composed = ExportComposer.Compose(source, new PixelRect(0, 0, 180, 120), selection, new Annotation[] { rect }, 1.0);

            string directory = Path.Combine(Path.GetTempPath(), "xhai-tests-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "截图_测试.png");
            try
            {
                PngWriter.Save(composed, path);

                Assert.True(File.Exists(path));
                Assert.True(new FileInfo(path).Length > 100);

                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                BitmapSource decoded = decoder.Frames[0];

                Assert.Equal(100, decoded.PixelWidth);
                Assert.Equal(80, decoded.PixelHeight);
                Assert.Equal(TestPixels.ReadBgra(composed), TestPixels.ReadBgra(decoded));
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, recursive: true);
                }
            }
        });
    }
}
