using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Magnifier;

namespace XhaiScreenCapture.Tests;

public class PixelSamplerTests
{
    // 3×2 测试图，每个像素颜色由 (R,G,B) 唯一标识。
    private static readonly RgbColor[,] Colors =
    {
        { new RgbColor(10, 20, 30), new RgbColor(40, 50, 60), new RgbColor(70, 80, 90) },
        { new RgbColor(100, 110, 120), new RgbColor(130, 140, 150), new RgbColor(160, 170, 180) },
    };

    private static byte[] CreateBuffer(int width, int height, int stride, out RgbColor[,] colors)
    {
        colors = Colors;
        var buffer = new byte[stride * height];
        Array.Fill(buffer, (byte)0xEE); // 填充区/未使用字节用干扰值
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                RgbColor c = Colors[y, x];
                int i = y * stride + x * 4;
                buffer[i] = c.B;
                buffer[i + 1] = c.G;
                buffer[i + 2] = c.R;
                buffer[i + 3] = 0; // 原 GDI 缓冲区的 Alpha 不可信，采样不得依赖它
            }
        }

        return buffer;
    }

    [Theory]
    [InlineData(0, 0, 10, 20, 30)]
    [InlineData(1, 0, 40, 50, 60)]
    [InlineData(2, 1, 160, 170, 180)]
    public void GetPixel_ReadsBgrInCorrectOrder(int x, int y, byte r, byte g, byte b)
    {
        byte[] buffer = CreateBuffer(3, 2, 12, out _);

        RgbColor color = PixelSampler.GetPixel(buffer, 3, 2, 12, x, y);

        Assert.Equal(new RgbColor(r, g, b), color);
    }

    [Theory]
    [InlineData(-5, -9, 10, 20, 30)]
    [InlineData(99, 0, 70, 80, 90)]
    [InlineData(0, 99, 100, 110, 120)]
    [InlineData(-1, 50, 100, 110, 120)]
    public void GetPixel_OutOfRangeCoordinatesClampToImage(int x, int y, byte r, byte g, byte b)
    {
        byte[] buffer = CreateBuffer(3, 2, 12, out _);

        Assert.Equal(new RgbColor(r, g, b), PixelSampler.GetPixel(buffer, 3, 2, 12, x, y));
    }

    [Fact]
    public void GetNeighborhood_ClampsEdgesAndPlacesCenterAtExpectedIndex()
    {
        byte[] buffer = CreateBuffer(3, 2, 12, out RgbColor[,] colors);

        RgbColor[] neighborhood = PixelSampler.GetNeighborhood(buffer, 3, 2, 12, centerX: 0, centerY: 0, radius: 1);

        Assert.Equal(9, neighborhood.Length);
        // 行优先 3×3：越界部分取最近的边缘像素。
        RgbColor[] expected =
        {
            colors[0, 0], colors[0, 0], colors[0, 1],
            colors[0, 0], colors[0, 0], colors[0, 1],
            colors[1, 0], colors[1, 0], colors[1, 1],
        };
        Assert.Equal(expected, neighborhood);
        Assert.Equal(colors[0, 0], neighborhood[1 * 3 + 1]);
        Assert.Equal(PixelSampler.GetPixel(buffer, 3, 2, 12, 0, 0), neighborhood[4]);
    }

    [Fact]
    public void GetNeighborhood_Radius7_Produces15By15WithCursorPixelInCenter()
    {
        byte[] buffer = CreateBuffer(3, 2, 12, out RgbColor[,] colors);

        RgbColor[] neighborhood = PixelSampler.GetNeighborhood(buffer, 3, 2, 12, centerX: 2, centerY: 1, radius: MagnifierMetrics.SampleRadius);

        int size = MagnifierMetrics.SampleSize;
        Assert.Equal(15, size);
        Assert.Equal(225, neighborhood.Length);
        Assert.Equal(colors[1, 2], neighborhood[7 * size + 7]);
        Assert.Equal(colors[0, 0], neighborhood[0]);          // 左上角 (dx=-7,dy=-7) 夹到 (0,0)
        Assert.Equal(colors[1, 2], neighborhood[^1]);         // 右下角越界，夹到光标像素 (2,1)
        Assert.Equal(colors[0, 0], neighborhood[1 * size + 2]); // 行 dy=-6→y=0，列 dx=-5→x=0
    }

    [Fact]
    public void GetNeighborhood_SupportsStrideLargerThanWidthTimesFour()
    {
        const int stride = 12; // width=2 → 每行末尾 4 字节填充
        var buffer = new byte[stride * 2];
        Array.Fill(buffer, (byte)0xFF);
        void Set(int x, int y, byte r, byte g, byte b)
        {
            int i = y * stride + x * 4;
            buffer[i] = b;
            buffer[i + 1] = g;
            buffer[i + 2] = r;
            buffer[i + 3] = 255;
        }

        Set(0, 0, 1, 2, 3);
        Set(1, 0, 4, 5, 6);
        Set(0, 1, 7, 8, 9);
        Set(1, 1, 10, 11, 12);

        RgbColor[] neighborhood = PixelSampler.GetNeighborhood(buffer, 2, 2, stride, 0, 0, 1);

        Assert.Equal(new RgbColor(1, 2, 3), neighborhood[4]);
        Assert.Equal(new RgbColor(4, 5, 6), neighborhood[5]);
        Assert.Equal(new RgbColor(7, 8, 9), neighborhood[7]);
        Assert.Equal(new RgbColor(10, 11, 12), neighborhood[8]);
    }

    [Fact]
    public void Methods_RejectInvalidArguments()
    {
        byte[] buffer = new byte[16];

        Assert.Throws<ArgumentOutOfRangeException>(() => PixelSampler.GetPixel(buffer, 0, 2, 0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => PixelSampler.GetPixel(buffer, 2, 2, 4, 0, 0));
        Assert.Throws<ArgumentException>(() => PixelSampler.GetPixel(new byte[8], 2, 2, 8, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => PixelSampler.GetNeighborhood(buffer, 2, 2, 8, 0, 0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => PixelSampler.GetNeighborhood(buffer, 2, 2, 8, 0, 0, PixelSampler.MaxRadius + 1));
    }

    [Fact]
    public void RgbColor_FormatsHexAndRgbText()
    {
        Assert.Equal("#FF3B30", RgbColor.Red.ToHex());
        Assert.Equal("RGB(255, 59, 48)", RgbColor.Red.ToRgbString());
        Assert.Equal("#0005FF", new RgbColor(0, 5, 255).ToHex());
        Assert.Equal("RGB(0, 5, 255)", new RgbColor(0, 5, 255).ToRgbString());
    }

    [Fact]
    public void MagnifierMetrics_MatchDesignTargets()
    {
        Assert.Equal(15, MagnifierMetrics.SampleSize);
        Assert.Equal(15, MagnifierMetrics.SampleRadius * 2 + 1);
        Assert.InRange(MagnifierMetrics.GridSizeDip, 150.0, 200.0);
        Assert.Equal(179.0, MagnifierMetrics.PanelWidthDip, 6);
        Assert.Equal(237.0, MagnifierMetrics.PanelHeightDip, 6);
    }
}

public class MagnifierLayoutTests
{
    [Fact]
    public void Compute_InCenter_PlacesAboveRightOfCursor()
    {
        MagnifierPlacement p = MagnifierLayout.Compute(600, 500, 1280, 720);

        Assert.False(p.FlippedX);
        Assert.False(p.FlippedY);
        Assert.Equal(620, p.LeftDip, 6);
        Assert.Equal(243, p.TopDip, 6); // 500 - 20 - 237
        Assert.Equal(627, p.GridLeftDip, 6);
        Assert.Equal(250, p.GridTopDip, 6);
    }

    [Fact]
    public void Compute_NearRightEdge_FlipsToLeftOfCursor()
    {
        MagnifierPlacement p = MagnifierLayout.Compute(1250, 500, 1280, 720);

        Assert.True(p.FlippedX);
        Assert.False(p.FlippedY);
        Assert.Equal(1051, p.LeftDip, 6); // 1250 - 20 - 179
        Assert.Equal(243, p.TopDip, 6);
        Assert.True(p.LeftDip + MagnifierMetrics.PanelWidthDip <= 1280 - MagnifierMetrics.EdgeMarginDip + 1e-9);
    }

    [Fact]
    public void Compute_NearTopEdge_FlipsBelowCursor()
    {
        MagnifierPlacement p = MagnifierLayout.Compute(600, 20, 1280, 720);

        Assert.False(p.FlippedX);
        Assert.True(p.FlippedY);
        Assert.Equal(620, p.LeftDip, 6);
        Assert.Equal(40, p.TopDip, 6); // 20 + 20
    }

    [Fact]
    public void Compute_NearTopRightCorner_FlipsBothAxes()
    {
        MagnifierPlacement p = MagnifierLayout.Compute(1260, 10, 1280, 720);

        Assert.True(p.FlippedX);
        Assert.True(p.FlippedY);
        Assert.Equal(1061, p.LeftDip, 6);
        Assert.Equal(30, p.TopDip, 6);
    }

    [Fact]
    public void Compute_NearBottom_KeepsPanelAboveCursor()
    {
        MagnifierPlacement p = MagnifierLayout.Compute(600, 710, 1280, 720);

        Assert.False(p.FlippedX);
        Assert.False(p.FlippedY);
        Assert.Equal(453, p.TopDip, 6);
        Assert.True(p.TopDip + MagnifierMetrics.PanelHeightDip <= 720 - 8 + 1e-9);
    }

    [Fact]
    public void Compute_LeftEdge_StillFitsToTheRight()
    {
        MagnifierPlacement p = MagnifierLayout.Compute(0, 500, 1280, 720);

        Assert.False(p.FlippedX);
        Assert.Equal(20, p.LeftDip, 6);
    }

    [Fact]
    public void Compute_ViewportSmallerThanPanel_ClampsToMargin()
    {
        MagnifierPlacement p = MagnifierLayout.Compute(50, 50, 150, 200);

        Assert.True(p.FlippedX);
        Assert.True(p.FlippedY);
        Assert.Equal(MagnifierMetrics.EdgeMarginDip, p.LeftDip, 6);
        Assert.Equal(MagnifierMetrics.EdgeMarginDip, p.TopDip, 6);
    }

    [Fact]
    public void Compute_AtExactFlipThresholds_StaysInsideViewport()
    {
        // 右边界刚好放得下：cursorX + 20 + 179 = 1280 - 8 → cursorX = 1073。
        MagnifierPlacement exactRight = MagnifierLayout.Compute(1073, 500, 1280, 720);
        Assert.False(exactRight.FlippedX);
        Assert.Equal(1093, exactRight.LeftDip, 6);
        Assert.Equal(1280 - 8, exactRight.LeftDip + MagnifierMetrics.PanelWidthDip, 6);

        // 再多 1 DIP 就翻到左侧。
        MagnifierPlacement overRight = MagnifierLayout.Compute(1074, 500, 1280, 720);
        Assert.True(overRight.FlippedX);
        Assert.Equal(1074 - 20 - 179, overRight.LeftDip, 6);

        // 上边界刚好放得下：y - 20 - 237 = 8 → cursorY = 265。
        MagnifierPlacement exactTop = MagnifierLayout.Compute(600, 265, 1280, 720);
        Assert.False(exactTop.FlippedY);
        Assert.Equal(8, exactTop.TopDip, 6);

        MagnifierPlacement overTop = MagnifierLayout.Compute(600, 264, 1280, 720);
        Assert.True(overTop.FlippedY);
        Assert.Equal(284, overTop.TopDip, 6);
    }

    [Fact]
    public void Compute_On150PercentMonitor_UsesDipCoordinates()
    {
        // 右屏物理区域 (2560,0,1920,1080)，150% → 逻辑 1280×720 DIP。
        var monitor = new MonitorInfo(@"\\.\DISPLAY2", new PixelRect(2560, 0, 1920, 1080), new PixelRect(2560, 0, 1920, 1040), 144, 144, false);
        DipPoint cursorDip = MonitorLayout.ToDip(monitor, new PixelPoint(2860, 150)); // 局部物理 (300,150) → DIP (200,100)
        DipPoint viewport = MonitorLayout.ToDipSize(monitor, monitor.Bounds.Width, monitor.Bounds.Height);
        Assert.Equal(new DipPoint(200, 100), cursorDip);
        Assert.Equal(new DipPoint(1280, 720), viewport);

        MagnifierPlacement p = MagnifierLayout.Compute(cursorDip.X, cursorDip.Y, viewport.X, viewport.Y);

        // 上方放不下（100-20-237<8）→ 翻到下方：y=120；右侧放得下：x=220。
        Assert.False(p.FlippedX);
        Assert.True(p.FlippedY);
        Assert.Equal(220, p.LeftDip, 6);
        Assert.Equal(120, p.TopDip, 6);
        Assert.Equal(227, p.GridLeftDip, 6);
        Assert.Equal(127, p.GridTopDip, 6);
    }

    [Fact]
    public void Compute_On150PercentMonitor_NearRightEdgeFlipsInDipSpace()
    {
        var monitor = new MonitorInfo(@"\\.\DISPLAY2", new PixelRect(2560, 0, 1920, 1080), new PixelRect(2560, 0, 1920, 1040), 144, 144, false);
        DipPoint cursorDip = MonitorLayout.ToDip(monitor, new PixelPoint(4400, 150)); // 局部物理 (1840,150) → DIP (1226.667,100)
        DipPoint viewport = MonitorLayout.ToDipSize(monitor, 1920, 1080);
        Assert.Equal(1226.6666667, cursorDip.X, 5);
        Assert.Equal(100, cursorDip.Y, 6);

        MagnifierPlacement p = MagnifierLayout.Compute(cursorDip.X, cursorDip.Y, viewport.X, viewport.Y);

        Assert.True(p.FlippedX);
        Assert.True(p.FlippedY);
        Assert.Equal(cursorDip.X - 20 - MagnifierMetrics.PanelWidthDip, p.LeftDip, 5); // 1027.667
        Assert.Equal(120, p.TopDip, 6);
        Assert.True(p.LeftDip >= 8 && p.LeftDip + MagnifierMetrics.PanelWidthDip <= 1280 - 8);
    }

    [Fact]
    public void Compute_On125PercentMonitor_UsesDipCoordinates()
    {
        // 第三屏物理区域 (0,1440,2560,1440)，125% → 逻辑 2048×1152 DIP。
        var monitor = new MonitorInfo(@"\\.\DISPLAY3", new PixelRect(0, 1440, 2560, 1440), new PixelRect(0, 1440, 2560, 1400), 120, 120, false);
        DipPoint cursorDip = MonitorLayout.ToDip(monitor, new PixelPoint(2400, 1540)); // 局部物理 (2400,100) → DIP (1920,80)
        DipPoint viewport = MonitorLayout.ToDipSize(monitor, 2560, 1440);
        Assert.Equal(new DipPoint(1920, 80), cursorDip);
        Assert.Equal(new DipPoint(2048, 1152), viewport);

        MagnifierPlacement p = MagnifierLayout.Compute(cursorDip.X, cursorDip.Y, viewport.X, viewport.Y);

        Assert.True(p.FlippedX);
        Assert.True(p.FlippedY);
        Assert.Equal(1920 - 20 - MagnifierMetrics.PanelWidthDip, p.LeftDip, 6); // 1721
        Assert.Equal(100, p.TopDip, 6); // 80 + 20
        Assert.Equal(1728, p.GridLeftDip, 6);
    }

    [Fact]
    public void Compute_RejectsNaN()
    {
        Assert.Throws<ArgumentException>(() => MagnifierLayout.Compute(double.NaN, 100, 1280, 720));
        Assert.Throws<ArgumentException>(() => MagnifierLayout.Compute(100, 100, double.NaN, 720));
    }
}
