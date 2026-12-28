using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Pinning;

namespace XhaiScreenCapture.Tests;

public class PinZoomTests
{
    [Fact]
    public void InitialBounds_EqualsSelectionAtOneHundredPercent()
    {
        var selection = new PixelRect(1087, 160, 986, 693);

        Assert.Equal(selection, PinZoom.InitialBounds(selection));
        Assert.Throws<ArgumentOutOfRangeException>(() => PinZoom.InitialBounds(new PixelRect(0, 0, 0, 10)));
    }

    [Theory]
    [InlineData(200, 100, 1.0, 200, 100)]
    [InlineData(200, 100, 1.1, 220, 110)]
    [InlineData(200, 100, 0.9, 180, 90)]
    [InlineData(200, 100, 0.1, 20, 10)]
    [InlineData(200, 100, 8.0, 1600, 800)]
    [InlineData(333, 177, 1.1, 366, 195)] // 366.3→366；194.7→195（四舍五入）
    [InlineData(333, 177, 0.1, 33, 18)]   // 33.3→33；17.7→18
    [InlineData(200, 100, 99.0, 1600, 800)] // 超出上限按 800% 夹紧
    [InlineData(200, 100, 0.001, 20, 10)]   // 低于下限按 10% 夹紧
    public void ComputePixelSize_ScalesAndClamps(int imageW, int imageH, double zoom, int expectedW, int expectedH)
    {
        Assert.Equal((expectedW, expectedH), PinZoom.ComputePixelSize(imageW, imageH, zoom));
    }

    [Fact]
    public void ZoomIn_AtCenterAnchor_KeepsCenterFixed()
    {
        var bounds = new PixelRect(100, 100, 200, 100);

        PinZoomResult result = PinZoom.ZoomAt(bounds, 200, 100, 1.0, wheelDelta: 120, new PixelPoint(200, 150));

        Assert.True(result.Changed);
        Assert.Equal(1.1, result.Zoom, 6);
        Assert.Equal(new PixelRect(90, 95, 220, 110), result.Bounds);
        // 锚点在窗口内的相对位置保持 0.5, 0.5
        Assert.Equal(0.5, (200 - result.Bounds.X) / (double)result.Bounds.Width, 6);
        Assert.Equal(0.5, (150 - result.Bounds.Y) / (double)result.Bounds.Height, 6);
    }

    [Fact]
    public void ZoomOut_AtCenterAnchor_KeepsCenterFixed()
    {
        var bounds = new PixelRect(100, 100, 200, 100);

        PinZoomResult result = PinZoom.ZoomAt(bounds, 200, 100, 1.0, wheelDelta: -120, new PixelPoint(200, 150));

        Assert.True(result.Changed);
        Assert.Equal(0.9, result.Zoom, 6);
        Assert.Equal(new PixelRect(110, 105, 180, 90), result.Bounds);
    }

    [Fact]
    public void Zoom_AtTopLeftAnchor_OnlyGrowsRightAndDown()
    {
        var bounds = new PixelRect(100, 100, 200, 100);

        PinZoomResult result = PinZoom.ZoomAt(bounds, 200, 100, 1.0, 120, new PixelPoint(100, 100));

        Assert.Equal(new PixelRect(100, 100, 220, 110), result.Bounds);
    }

    [Fact]
    public void Zoom_AtBottomRightAnchor_OnlyGrowsLeftAndUp()
    {
        var bounds = new PixelRect(100, 100, 200, 100);

        PinZoomResult result = PinZoom.ZoomAt(bounds, 200, 100, 1.0, 120, new PixelPoint(300, 200));

        Assert.Equal(new PixelRect(80, 90, 220, 110), result.Bounds);
        // 右下角 (300,200) 仍是新窗口右下角
        Assert.Equal(300, result.Bounds.Right);
        Assert.Equal(200, result.Bounds.Bottom);
    }

    [Fact]
    public void Zoom_AtArbitraryAnchor_KeepsAnchorContentPointStable()
    {
        var bounds = new PixelRect(500, 300, 333, 177);
        var anchor = new PixelPoint(600, 350); // 相对位置约 (100/333, 50/177)

        PinZoomResult result = PinZoom.ZoomAt(bounds, 333, 177, 1.0, 120, anchor);

        Assert.Equal(1.1, result.Zoom, 6);
        Assert.Equal(PinZoom.ComputePixelSize(333, 177, 1.1), (result.Bounds.Width, result.Bounds.Height));
        double beforeX = (anchor.X - bounds.X) / (double)bounds.Width;
        double afterX = (anchor.X - result.Bounds.X) / (double)result.Bounds.Width;
        double beforeY = (anchor.Y - bounds.Y) / (double)bounds.Height;
        double afterY = (anchor.Y - result.Bounds.Y) / (double)result.Bounds.Height;
        Assert.True(Math.Abs(beforeX - afterX) < 0.01, $"{beforeX} vs {afterX}");
        Assert.True(Math.Abs(beforeY - afterY) < 0.01, $"{beforeY} vs {afterY}");
    }

    [Fact]
    public void Zoom_AnchorOutsideBounds_IsClampedToWindowEdge()
    {
        var bounds = new PixelRect(100, 100, 200, 100);

        PinZoomResult farLeft = PinZoom.ZoomAt(bounds, 200, 100, 1.0, 120, new PixelPoint(0, 0));
        Assert.Equal(new PixelRect(0, 0, 220, 110), farLeft.Bounds);

        PinZoomResult farRight = PinZoom.ZoomAt(bounds, 200, 100, 1.0, 120, new PixelPoint(5000, 5000));
        Assert.Equal(new PixelRect(4780, 4890, 220, 110), farRight.Bounds);
    }

    [Fact]
    public void Zoom_RespectsTenPercentStepAndRangeLimits()
    {
        var bounds = new PixelRect(0, 0, 200, 100);
        double zoom = 1.0;
        bounds = new PixelRect(100, 100, 200, 100);
        PixelRect current = bounds;

        for (int i = 0; i < 100; i++)
        {
            PinZoomResult step = PinZoom.ZoomAt(current, 200, 100, zoom, 120, new PixelPoint(200, 150));
            if (step.Changed)
            {
                current = step.Bounds;
                zoom = step.Zoom;
            }
        }

        Assert.Equal(PinZoom.MaxZoom, zoom, 6);
        Assert.Equal((1600, 800), (current.Width, current.Height));

        PinZoomResult atMax = PinZoom.ZoomAt(current, 200, 100, zoom, 120, new PixelPoint(200, 150));
        Assert.False(atMax.Changed);
        Assert.Equal(current, atMax.Bounds);

        for (int i = 0; i < 100; i++)
        {
            PinZoomResult step = PinZoom.ZoomAt(current, 200, 100, zoom, -120, new PixelPoint(200, 150));
            if (step.Changed)
            {
                current = step.Bounds;
                zoom = step.Zoom;
            }
        }

        Assert.Equal(PinZoom.MinZoom, zoom, 6);
        Assert.Equal((20, 10), (current.Width, current.Height));

        PinZoomResult atMin = PinZoom.ZoomAt(current, 200, 100, zoom, -120, new PixelPoint(200, 150));
        Assert.False(atMin.Changed);
        Assert.Equal(current, atMin.Bounds);
    }

    [Fact]
    public void Zoom_ZeroDeltaOrInvalidArguments()
    {
        var bounds = new PixelRect(10, 10, 100, 50);

        PinZoomResult unchanged = PinZoom.ZoomAt(bounds, 100, 50, 1.0, 0, new PixelPoint(20, 20));
        Assert.False(unchanged.Changed);
        Assert.Equal(bounds, unchanged.Bounds);

        Assert.Throws<ArgumentOutOfRangeException>(() => PinZoom.ZoomAt(bounds, 0, 50, 1.0, 120, new PixelPoint(0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => PinZoom.ZoomAt(bounds, 100, 50, 1.0, 120, new PixelPoint(0, 0), step: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => PinZoom.ZoomAt(new PixelRect(0, 0, 0, 10), 100, 50, 1.0, 120, new PixelPoint(0, 0)));
    }

    [Fact]
    public void AdjustOpacity_StepAndLimits()
    {
        Assert.Equal((1.0, false), PinZoom.AdjustOpacity(1.0, 120));
        Assert.Equal((0.9, true), PinZoom.AdjustOpacity(1.0, -120));
        Assert.Equal((1.0, true), PinZoom.AdjustOpacity(0.9, 120));
        Assert.Equal((PinZoom.MinOpacity, false), PinZoom.AdjustOpacity(PinZoom.MinOpacity, -120));
        Assert.Equal((0.4, true), PinZoom.AdjustOpacity(PinZoom.MinOpacity, 120));
        Assert.Equal((1.0, false), PinZoom.AdjustOpacity(1.0, 0));
        Assert.Equal((1.0, false), PinZoom.AdjustOpacity(5.0, 120)); // 高于上限先夹到 1.0
    }
}

public class OcrScaleTests
{
    [Fact]
    public void Compute_WithinMaxDimension_IsUnscaled()
    {
        OcrScaleInfo info = OcrScale.Compute(800, 600, 1000);

        Assert.False(info.WasScaled);
        Assert.Equal((800, 600, 800, 600), (info.SourceWidth, info.SourceHeight, info.TargetWidth, info.TargetHeight));
        Assert.Equal(1.0, info.ScaleX);
        Assert.Equal(1.0, info.ScaleY);
    }

    [Fact]
    public void Compute_ExactlyAtMaxDimension_IsUnscaled()
    {
        OcrScaleInfo info = OcrScale.Compute(2000, 1000, 2000);
        Assert.False(info.WasScaled);
    }

    [Fact]
    public void Compute_WideImage_ScalesProportionallyToMaxDimension()
    {
        OcrScaleInfo info = OcrScale.Compute(4000, 1000, 2000);

        Assert.True(info.WasScaled);
        Assert.Equal((2000, 500), (info.TargetWidth, info.TargetHeight));
        Assert.Equal(0.5, info.ScaleX, 9);
        Assert.Equal(0.5, info.ScaleY, 9);
        Assert.True(Math.Max(info.TargetWidth, info.TargetHeight) <= 2000);
    }

    [Fact]
    public void Compute_TallImage_ScalesProportionally()
    {
        OcrScaleInfo info = OcrScale.Compute(1000, 5000, 2000);

        Assert.True(info.WasScaled);
        Assert.Equal((400, 2000), (info.TargetWidth, info.TargetHeight));
        Assert.Equal(0.4, info.ScaleX, 9);
        Assert.Equal(0.4, info.ScaleY, 9);
        Assert.Equal((1000, 5000), (info.SourceWidth, info.SourceHeight));
    }

    [Fact]
    public void Compute_ExtremeAspectRatio_KeepsAtLeastOnePixel()
    {
        OcrScaleInfo info = OcrScale.Compute(10000, 3, 1000);

        Assert.Equal(1000, info.TargetWidth);
        Assert.Equal(1, info.TargetHeight);
        Assert.True(info.ScaleY > 0);
    }

    [Fact]
    public void Compute_RejectsInvalidArguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OcrScale.Compute(0, 100, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => OcrScale.Compute(100, 0, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => OcrScale.Compute(100, 100, 0));
    }

    [Fact]
    public void MapRectToOriginal_Unscaled_IsIdentity()
    {
        OcrScaleInfo info = OcrScale.Compute(800, 600, 1000);
        var rect = new OcrRect(10.5, 20.25, 100, 30);

        Assert.Equal(rect, OcrScale.MapRectToOriginal(rect, info));
    }

    [Fact]
    public void MapRectToOriginal_Scaled_MapsBackToOriginalCoordinates()
    {
        OcrScaleInfo info = OcrScale.Compute(4000, 1000, 2000); // 0.5
        var scaled = new OcrRect(100, 50, 40, 20);

        OcrRect mapped = OcrScale.MapRectToOriginal(scaled, info);

        Assert.Equal(new OcrRect(200, 100, 80, 40), mapped);
    }

    [Fact]
    public void MapRectToOriginal_TallImage_UsesSeparateScaleAxes()
    {
        OcrScaleInfo info = OcrScale.Compute(1000, 5000, 2000); // 0.4
        var scaled = new OcrRect(40, 200, 20, 100);

        OcrRect mapped = OcrScale.MapRectToOriginal(scaled, info);

        Assert.Equal(100, mapped.X, 6);
        Assert.Equal(500, mapped.Y, 6);
        Assert.Equal(50, mapped.Width, 6);
        Assert.Equal(250, mapped.Height, 6);
    }

    [Fact]
    public void MapRectToOriginal_ClampsToSourceBounds()
    {
        OcrScaleInfo info = OcrScale.Compute(4000, 1000, 2000);
        var overshoot = new OcrRect(990, 490, 100, 100); // 映射后超出 4000/1000

        OcrRect mapped = OcrScale.MapRectToOriginal(overshoot, info);

        Assert.Equal(1980, mapped.X, 6);
        Assert.Equal(980, mapped.Y, 6);
        Assert.Equal(200, mapped.Width, 6);
        Assert.Equal(20, mapped.Height, 6);
    }

    [Theory]
    [InlineData(double.NaN, 0, 10, 10)]
    [InlineData(0, 0, -5, 10)]
    [InlineData(0, 0, 10, 0)]
    public void MapRectToOriginal_InvalidRects_ReturnZero(double x, double y, double w, double h)
    {
        OcrScaleInfo info = OcrScale.Compute(800, 600, 1000);
        Assert.Equal(new OcrRect(0, 0, 0, 0), OcrScale.MapRectToOriginal(new OcrRect(x, y, w, h), info));
    }

    [Fact]
    public void NormalizeLine_And_JoinLines()
    {
        Assert.Equal("你好，世界 Hello 2026", OcrText.NormalizeLine("  你好，世界 Hello 2026  "));
        Assert.Equal("line1 line2", OcrText.NormalizeLine("line1\r\nline2\n"));
        Assert.Equal(string.Empty, OcrText.NormalizeLine("   \t "));
        Assert.Equal(string.Empty, OcrText.NormalizeLine(null));

        string joined = OcrText.JoinLines(new[] { " 第一行 ", "", "   ", "第二行 Hello", "\t第三行\t" });
        Assert.Equal("第一行\n第二行 Hello\n第三行", joined);
        Assert.Equal(string.Empty, OcrText.JoinLines(Array.Empty<string>()));
        Assert.Equal(string.Empty, OcrText.JoinLines(null));
    }

    [Fact]
    public void PinFileName_UsesPinPrefixAndTimestampPattern()
    {
        Assert.Equal("贴图_20261228_010203.png", CaptureNaming.FormatPinPngFileName(new DateTime(2026, 12, 28, 1, 2, 3)));
        Assert.Equal("截图_20261228_010203.png", CaptureNaming.FormatPngFileName(new DateTime(2026, 12, 28, 1, 2, 3)));
    }
}

public class OcrLineComposerTests
{
    private static OcrSegment Seg(string text, double x, double w, double h = 20, double y = 0) =>
        new(text, new OcrRect(x, y, w, h));

    [Fact]
    public void Composer_RemovesCjkSpacing_AndKeepsMixedTextReadable()
    {
        var segments = new[]
        {
            Seg("这", 0, 20), Seg("是", 20, 20), Seg("一", 40, 20), Seg("块", 60, 20),
            Seg("，", 80, 20),
            Seg("世", 100, 20), Seg("界", 120, 20),
            Seg("Hello", 148, 50),
            Seg("2026", 205, 40),
        };

        Assert.Equal("这是一块，世界 Hello 2026", OcrLineComposer.Compose(segments));
    }

    [Fact]
    public void Composer_JoinsSplitLatinWord_AndKeepsRealWordSpaces()
    {
        // “Th”+“e” 间隙 -1px 远小于阈值 → 合并为 The；“quick” 间隙 7px（> 0.14*20=2.8）→ 保留空格
        var segments = new[]
        {
            Seg("Th", 0, 18), Seg("e", 17, 10), Seg("quick", 34, 44), Seg("brown", 86, 50),
        };

        Assert.Equal("The quick brown", OcrLineComposer.Compose(segments));
    }

    [Fact]
    public void Composer_WordSpaceThreshold_HandlesDescenderHeightAndIntraWordSplits()
    {
        // OCR 词框高度包含下伸部（jumps 高 31，fox 高 24），间隙 5px：5/31≈0.161 > 0.14 → 保留空格
        Assert.Equal("fox jumps", OcrLineComposer.Compose(new[] { Seg("fox", 0, 44, 24), Seg("jumps", 49, 90, 31) }));

        // 词内被拆开（间隙 1px，1/24≈0.042 < 0.14）→ 重新拼接，不插空格
        Assert.Equal("The", OcrLineComposer.Compose(new[] { Seg("Th", 0, 18, 24), Seg("e", 19, 10, 24) }));
    }

    [Fact]
    public void Composer_AttachesPunctuationAndHandlesBrackets()
    {
        var segments = new[]
        {
            Seg("dog", 0, 30), Seg(".", 31, 4), Seg("0123", 45, 40),
        };
        Assert.Equal("dog. 0123", OcrLineComposer.Compose(segments));

        var brackets = new[]
        {
            Seg("(", 0, 6), Seg("test", 18, 30), Seg(")", 49, 6), Seg("next", 65, 30),
        };
        Assert.Equal("(test) next", OcrLineComposer.Compose(brackets));
    }

    [Fact]
    public void Composer_CjkCjk_NeverGetsSpace_EvenWithLargeGap_CjkLatinUsesGap()
    {
        Assert.Equal("你好", OcrLineComposer.Compose(new[] { Seg("你", 0, 20), Seg("好", 100, 20) }));
        Assert.Equal("界A", OcrLineComposer.Compose(new[] { Seg("界", 0, 20), Seg("A", 22, 12) }));
        Assert.Equal("界 A", OcrLineComposer.Compose(new[] { Seg("界", 0, 20), Seg("A", 30, 12) }));
    }

    [Fact]
    public void Composer_FullwidthPunctuation_DoesNotGetSpacesEvenWithGap()
    {
        var segments = new[]
        {
            Seg("第二行", 0, 60), Seg("：", 60, 20), Seg("矩形", 90, 40), Seg("、", 130, 20), Seg("Hello", 165, 50),
        };

        Assert.Equal("第二行：矩形、Hello", OcrLineComposer.Compose(segments));
        Assert.False(OcrLineComposer.ShouldInsertSpace(Seg("，", 0, 20), Seg("A", 40, 12)));
        Assert.False(OcrLineComposer.ShouldInsertSpace(Seg("A", 0, 12), Seg("，", 40, 20)));
    }

    [Fact]
    public void Composer_HandlesNullEmptyAndZeroHeight()
    {
        Assert.Equal(string.Empty, OcrLineComposer.Compose(null));
        Assert.Equal(string.Empty, OcrLineComposer.Compose(Array.Empty<OcrSegment>()));
        Assert.Equal("A B", OcrLineComposer.Compose(new[] { Seg(" A ", 0, 10), Seg("", 5, 0), Seg("  ", 5, 0), Seg("B", 30, 10) }));
        // 高度为 0 时没有可用的字高参考：不插入空格
        Assert.Equal("AB", OcrLineComposer.Compose(new[] { Seg("A", 0, 10, 0), Seg("B", 30, 10, 0) }));
    }

    [Fact]
    public void Composer_CharacterClassification()
    {
        Assert.True(OcrLineComposer.IsCjk('你'));
        Assert.True(OcrLineComposer.IsCjk('あ'));
        Assert.True(OcrLineComposer.IsCjk('한'));
        Assert.False(OcrLineComposer.IsCjk('A'));
        Assert.False(OcrLineComposer.IsCjk('1'));
        Assert.True(OcrLineComposer.IsCjkPunctuation('，'));
        Assert.True(OcrLineComposer.IsCjkPunctuation('。'));
        Assert.False(OcrLineComposer.IsCjkPunctuation('.'));
    }
}
