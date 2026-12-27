using System.IO;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Input;

namespace XhaiScreenCapture.Tests;

public class MosaicPixelatorTests
{
    private static void SetPixel(byte[] bgra, int width, int x, int y, byte b, byte g, byte r)
    {
        int i = (y * width + x) * 4;
        bgra[i] = b;
        bgra[i + 1] = g;
        bgra[i + 2] = r;
        bgra[i + 3] = 0; // 原 GDI 缓冲区的 Alpha 不可信，像素化后必须重新写为 255
    }

    private static (byte B, byte G, byte R, byte A) GetPixel(byte[] bgra, int width, int x, int y)
    {
        int i = (y * width + x) * 4;
        return (bgra[i], bgra[i + 1], bgra[i + 2], bgra[i + 3]);
    }

    [Fact]
    public void Pixelate_EachBlockBecomesUniformAverageAndOpaque()
    {
        const int width = 4;
        const int height = 4;
        var source = new byte[width * height * 4];

        // 四个 2×2 块，每块颜色不同。
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int block = (y / 2) * 2 + (x / 2);
                SetPixel(source, width, x, y, (byte)(10 + block * 40), (byte)(20 + block * 30), (byte)(30 + block * 20));
            }
        }

        byte[] result = MosaicPixelator.Pixelate(source, width, height, width * 4, blockSize: 2);

        for (int block = 0; block < 4; block++)
        {
            int bx = (block % 2) * 2;
            int by = (block / 2) * 2;
            var expected = ((byte)(10 + block * 40), (byte)(20 + block * 30), (byte)(30 + block * 20), (byte)255);
            for (int y = by; y < by + 2; y++)
            {
                for (int x = bx; x < bx + 2; x++)
                {
                    Assert.Equal(expected, GetPixel(result, width, x, y));
                }
            }
        }
    }

    [Fact]
    public void Pixelate_AveragesPixelsWithinBlock_AndHandlesPartialEdgeBlocks()
    {
        const int width = 3;
        const int height = 3;
        var source = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                SetPixel(source, width, x, y, (byte)(x * 10), (byte)(y * 10), 100);
            }
        }

        byte[] result = MosaicPixelator.Pixelate(source, width, height, width * 4, blockSize: 2);

        // 左上 2×2：B = (0+10+0+10)/4 = 5，G = (0+0+10+10)/4 = 5。
        Assert.Equal(((byte)5, (byte)5, (byte)100, (byte)255), GetPixel(result, width, 0, 0));
        Assert.Equal(GetPixel(result, width, 0, 0), GetPixel(result, width, 1, 1));

        // 右上 1×2 边缘块：x=2 → B=20，G=(0+10)/2=5。
        Assert.Equal(((byte)20, (byte)5, (byte)100, (byte)255), GetPixel(result, width, 2, 0));
        Assert.Equal(GetPixel(result, width, 2, 0), GetPixel(result, width, 2, 1));

        // 左下 2×1 边缘块：B=(0+10)/2=5，G=20。
        Assert.Equal(((byte)5, (byte)20, (byte)100, (byte)255), GetPixel(result, width, 0, 2));
        Assert.Equal(GetPixel(result, width, 0, 2), GetPixel(result, width, 1, 2));

        // 右下 1×1：原样颜色，Alpha=255。
        Assert.Equal(((byte)20, (byte)20, (byte)100, (byte)255), GetPixel(result, width, 2, 2));
    }

    [Fact]
    public void Pixelate_SupportsStrideLargerThanWidthTimesFour()
    {
        const int width = 2;
        const int height = 2;
        const int stride = 12; // width*4 = 8，每行多 4 字节填充
        var source = new byte[stride * height];
        for (int i = 0; i < source.Length; i++)
        {
            source[i] = 200; // 填充区域是干扰数据
        }

        SetPixel(source, stride / 4, 0, 0, 10, 20, 30);
        SetPixel(source, stride / 4, 1, 0, 20, 40, 60);
        SetPixel(source, stride / 4, 0, 1, 30, 60, 90);
        SetPixel(source, stride / 4, 1, 1, 40, 80, 120);

        byte[] result = MosaicPixelator.Pixelate(source, width, height, stride, blockSize: 4);

        Assert.Equal(width * height * 4, result.Length);
        Assert.Equal(((byte)25, (byte)50, (byte)75, (byte)255), GetPixel(result, width, 0, 0));
        Assert.Equal(((byte)25, (byte)50, (byte)75, (byte)255), GetPixel(result, width, 1, 1));
    }

    [Fact]
    public void Pixelate_RejectsInvalidArguments()
    {
        byte[] buffer = new byte[16];

        Assert.Throws<ArgumentOutOfRangeException>(() => MosaicPixelator.Pixelate(buffer, 0, 2, 0, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => MosaicPixelator.Pixelate(buffer, 2, 2, 8, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MosaicPixelator.Pixelate(buffer, 2, 2, 4, 2));
        Assert.Throws<ArgumentException>(() => MosaicPixelator.Pixelate(new byte[8], 2, 2, 8, 2));
    }
}

public class HotkeyGestureTests
{
    [Fact]
    public void Default_IsAltA()
    {
        Assert.Equal("Alt+A", HotkeyGesture.Default.ToDisplayString());
        Assert.Equal(HotkeyModifiers.Alt, HotkeyGesture.Default.Modifiers);
        Assert.Equal(0x41, HotkeyGesture.Default.VirtualKey);
        Assert.Equal(0x4001, HotkeyGesture.Default.ToWin32Modifiers()); // MOD_ALT | MOD_NOREPEAT
    }

    [Theory]
    [InlineData("Alt+A", "Alt+A", HotkeyModifiers.Alt, 0x41, 0x4001)]
    [InlineData("alt+a", "Alt+A", HotkeyModifiers.Alt, 0x41, 0x4001)]
    [InlineData("Ctrl+Shift+F1", "Ctrl+Shift+F1", HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x70, 0x4006)]
    [InlineData("control+alt+p", "Ctrl+Alt+P", HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x50, 0x4003)]
    [InlineData("Win+PrintScreen", "Win+PrintScreen", HotkeyModifiers.Windows, 0x2C, 0x4008)]
    [InlineData("Shift+1", "Shift+1", HotkeyModifiers.Shift, 0x31, 0x4004)]
    [InlineData("F12", "F12", HotkeyModifiers.None, 0x7B, 0x4000)]
    [InlineData("PrintScreen", "PrintScreen", HotkeyModifiers.None, 0x2C, 0x4000)]
    [InlineData("Alt + Shift + F24", "Alt+Shift+F24", HotkeyModifiers.Alt | HotkeyModifiers.Shift, 0x87, 0x4005)]
    [InlineData("Ctrl+Win+Alt+Shift+M", "Ctrl+Alt+Shift+Win+M", HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift | HotkeyModifiers.Windows, 0x4D, 0x400F)]
    public void TryParse_ValidGestures(string input, string display, HotkeyModifiers modifiers, int vk, int win32Modifiers)
    {
        bool ok = HotkeyGesture.TryParse(input, out HotkeyGesture gesture, out string error);

        Assert.True(ok, error);
        Assert.Equal(string.Empty, error);
        Assert.Equal(display, gesture.ToDisplayString());
        Assert.Equal(modifiers, gesture.Modifiers);
        Assert.Equal(vk, gesture.VirtualKey);
        Assert.Equal(win32Modifiers, gesture.ToWin32Modifiers());
    }

    [Fact]
    public void ParsedAltA_EqualsDefault()
    {
        Assert.True(HotkeyGesture.TryParse("Alt+A", out HotkeyGesture gesture, out _));
        Assert.Equal(HotkeyGesture.Default, gesture);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    [InlineData("Alt+")]
    [InlineData("Alt")]
    [InlineData("Alt+Alt+A")]
    [InlineData("Alt+Foo")]
    [InlineData("Meta+A")]
    [InlineData("Alt+F25")]
    [InlineData("Ctrl+Shift")]
    public void TryParse_InvalidGestures_ReturnFalseWithError(string? input)
    {
        bool ok = HotkeyGesture.TryParse(input, out _, out string error);

        Assert.False(ok);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}

public class CaptureNamingTests
{
    [Fact]
    public void FormatPngFileName_UsesTimestampPattern()
    {
        Assert.Equal("截图_20261227_090503.png", CaptureNaming.FormatPngFileName(new DateTime(2026, 12, 27, 9, 5, 3)));
        Assert.Equal("截图_20260101_000000.png", CaptureNaming.FormatPngFileName(new DateTime(2026, 1, 1, 0, 0, 0)));
    }

    [Fact]
    public void GetDefaultDirectory_IsPicturesScreenshots()
    {
        string dir = CaptureNaming.GetDefaultDirectory();

        Assert.Equal("Screenshots", Path.GetFileName(dir));
        Assert.Contains("Pictures", dir, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("shot", "shot.png")]
    [InlineData("shot.png", "shot.png")]
    [InlineData("shot.PNG", "shot.PNG")]
    [InlineData("截图_20261227_090503", "截图_20261227_090503.png")]
    [InlineData("a.jpg", "a.jpg.png")]
    public void EnsurePngExtension_AppendsOnlyWhenMissing(string input, string expected)
    {
        Assert.Equal(expected, CaptureNaming.EnsurePngExtension(input));
    }
}
