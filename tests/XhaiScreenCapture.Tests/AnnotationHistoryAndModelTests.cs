using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Tests;

public class AnnotationHistoryTests
{
    private static RectangleAnnotation Rect(int i) =>
        new(new PixelPoint(i, i), new PixelPoint(i + 10, i + 10)) { Color = RgbColor.Red, Width = StrokeWidthTier.Thin };

    [Fact]
    public void NewHistory_IsEmpty()
    {
        var history = new AnnotationHistory();

        Assert.Equal(0, history.AppliedCount);
        Assert.Equal(0, history.UndoCount);
        Assert.Equal(0, history.RedoCount);
        Assert.Null(history.LastApplied);
        Assert.Empty(history.Snapshot());
        Assert.False(history.Undo());
        Assert.False(history.Redo());
    }

    [Fact]
    public void DefaultCapacity_SupportsAtLeastTwentyUndoSteps()
    {
        var history = new AnnotationHistory();
        Assert.True(history.Capacity >= 20);

        for (int i = 0; i < 30; i++)
        {
            history.Add(Rect(i));
        }

        Assert.Equal(30, history.AppliedCount);
        int undone = 0;
        while (history.Undo())
        {
            undone++;
        }

        Assert.Equal(30, undone);
        Assert.Equal(0, history.AppliedCount);
        Assert.Equal(30, history.RedoCount);
    }

    [Fact]
    public void UndoAndRedo_RestoreAppliedAnnotationsInOrder()
    {
        var history = new AnnotationHistory();
        history.Add(Rect(1));
        history.Add(Rect(2));
        history.Add(Rect(3));

        Assert.True(history.Undo());
        Assert.True(history.Undo());
        Assert.Equal(1, history.AppliedCount);
        Assert.Equal(2, history.RedoCount);
        Assert.Equal(1, ((RectangleAnnotation)history.LastApplied!).Start.X);

        Assert.True(history.Redo());
        Assert.Equal(2, history.AppliedCount);
        Assert.Equal(2, ((RectangleAnnotation)history[1]).Start.X);
        Assert.Equal(1, history.RedoCount);
    }

    [Fact]
    public void AddingAfterUndo_ClearsRedoStack()
    {
        var history = new AnnotationHistory();
        history.Add(Rect(1));
        history.Add(Rect(2));
        history.Add(Rect(3));
        history.Undo();
        history.Undo();

        history.Add(Rect(99));

        Assert.Equal(2, history.AppliedCount);
        Assert.Equal(0, history.RedoCount);
        Assert.Equal(99, ((RectangleAnnotation)history[1]).Start.X);
        Assert.False(history.Redo());
    }

    [Fact]
    public void Capacity_EvictsOldestAnnotationsAndLimitsUndoDepth()
    {
        var history = new AnnotationHistory(capacity: 5);
        for (int i = 0; i < 8; i++)
        {
            history.Add(Rect(i));
        }

        Assert.Equal(5, history.AppliedCount);
        IReadOnlyList<Annotation> snapshot = history.Snapshot();
        Assert.Equal(new[] { 3, 4, 5, 6, 7 }, snapshot.Select(a => ((RectangleAnnotation)a).Start.X).ToArray());

        int undoSteps = 0;
        while (history.Undo())
        {
            undoSteps++;
        }

        Assert.Equal(5, undoSteps);
        Assert.Equal(5, history.RedoCount);
    }

    [Fact]
    public void Indexer_OnlyExposesAppliedAnnotations()
    {
        var history = new AnnotationHistory();
        history.Add(Rect(1));
        history.Add(Rect(2));
        history.Undo();

        Assert.Equal(1, ((RectangleAnnotation)history[0]).Start.X);
        Assert.Throws<ArgumentOutOfRangeException>(() => history[1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => history[-1]);
    }

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AnnotationHistory(0));
        Assert.Throws<ArgumentNullException>(() => new AnnotationHistory().Add(null!));
    }
}

public class AnnotationModelTests
{
    [Fact]
    public void Palette_HasFiveColorsInSpecifiedOrder()
    {
        Assert.Equal(5, RgbColor.Palette.Count);
        Assert.Equal(RgbColor.Red, RgbColor.Palette[0]);
        Assert.Equal(RgbColor.Yellow, RgbColor.Palette[1]);
        Assert.Equal(RgbColor.Green, RgbColor.Palette[2]);
        Assert.Equal(RgbColor.Blue, RgbColor.Palette[3]);
        Assert.Equal(RgbColor.White, RgbColor.Palette[4]);
    }

    [Fact]
    public void RgbColor_HexRoundTrip()
    {
        Assert.Equal("#FF3B30", RgbColor.Red.ToHex());
        Assert.Equal("#FFD60A", RgbColor.Yellow.ToHex());
        Assert.Equal(RgbColor.Green, RgbColor.FromHex("#34c759"));
        Assert.Equal(RgbColor.Blue, RgbColor.FromHex("0A84FF"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#FFF")]
    [InlineData("#GGGGGG")]
    [InlineData("1234567")]
    public void RgbColor_InvalidHex_Throws(string hex)
    {
        Assert.Throws<FormatException>(() => RgbColor.FromHex(hex));
    }

    [Fact]
    public void AllSixTools_HaveExpectedKindAndGeometry()
    {
        var rect = new RectangleAnnotation(new PixelPoint(1, 2), new PixelPoint(3, 4)) { Color = RgbColor.Blue, Width = StrokeWidthTier.Thick };
        var ellipse = new EllipseAnnotation(new PixelPoint(1, 2), new PixelPoint(3, 4));
        var arrow = new ArrowAnnotation(new PixelPoint(1, 2), new PixelPoint(3, 4));
        var pen = new FreehandAnnotation(new[] { new PixelPoint(1, 2), new PixelPoint(3, 4) });
        var mosaic = new MosaicAnnotation(new[] { new PixelPoint(1, 2), new PixelPoint(3, 4) });
        var text = new TextAnnotation(new PixelPoint(5, 6), "你好");

        Assert.Equal(ToolKind.Rectangle, rect.Tool);
        Assert.Equal(ToolKind.Ellipse, ellipse.Tool);
        Assert.Equal(ToolKind.Arrow, arrow.Tool);
        Assert.Equal(ToolKind.Pen, pen.Tool);
        Assert.Equal(ToolKind.Mosaic, mosaic.Tool);
        Assert.Equal(ToolKind.Text, text.Tool);
        Assert.Equal(RgbColor.Blue, rect.Color);
        Assert.Equal(StrokeWidthTier.Thick, rect.Width);
        Assert.Equal(10, mosaic.BlockSize);
        Assert.Equal(AnnotationMetrics.MosaicBlockPx, mosaic.BlockSize);
        Assert.True(mosaic.BlockSize is >= 8 and <= 12);
        Assert.Equal("你好", text.Text);
    }

    [Fact]
    public void FreehandAndMosaic_CopyPointSequence()
    {
        var points = new List<PixelPoint> { new(1, 1), new(2, 2) };
        var freehand = new FreehandAnnotation(points);
        var mosaic = new MosaicAnnotation(points);
        points.Add(new PixelPoint(3, 3));

        Assert.Equal(2, freehand.Points.Count);
        Assert.Equal(2, mosaic.Points.Count);
    }

    [Fact]
    public void Mosaic_RejectsNonPositiveBlockSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MosaicAnnotation(new[] { new PixelPoint(0, 0) }, 0));
    }

    [Fact]
    public void WithExpression_UpdatesGeometryAndPreservesStyle()
    {
        var original = new RectangleAnnotation(new PixelPoint(10, 10), new PixelPoint(10, 10)) { Color = RgbColor.Green, Width = StrokeWidthTier.Thin };

        RectangleAnnotation updated = original with { End = new PixelPoint(50, 60) };

        Assert.Equal(new PixelPoint(50, 60), updated.End);
        Assert.Equal(RgbColor.Green, updated.Color);
        Assert.Equal(StrokeWidthTier.Thin, updated.Width);
    }

    [Fact]
    public void StrokeWidthTiers_MapToIncreasingDipValues()
    {
        Assert.Equal(3.0, AnnotationMetrics.GetStrokeDip(StrokeWidthTier.Thin));
        Assert.Equal(5.0, AnnotationMetrics.GetStrokeDip(StrokeWidthTier.Medium));
        Assert.Equal(8.0, AnnotationMetrics.GetStrokeDip(StrokeWidthTier.Thick));
        Assert.Equal(7.5, AnnotationMetrics.ToPhysical(AnnotationMetrics.MediumDip, 1.5), 6);
    }
}

public class ArrowGeometryTests
{
    [Fact]
    public void HorizontalArrow_HasAlignedHeadAndShaftInsideHead()
    {
        ArrowShape? maybe = ArrowGeometry.Compute(new PixelPoint(10, 10), new PixelPoint(110, 10), thicknessPx: 5, renderScale: 1);

        Assert.NotNull(maybe);
        ArrowShape shape = maybe!.Value;
        Assert.Equal(25, shape.HeadLength, 6);
        Assert.Equal(new PixelPoint(110, 10), shape.Tip);
        Assert.Equal(85, shape.BaseLeft.X);
        Assert.Equal(85, shape.BaseRight.X);
        Assert.InRange(shape.BaseLeft.Y, 20, 21);
        Assert.InRange(shape.BaseRight.Y, -1, 0);
        Assert.InRange(shape.ShaftEnd.X, 88, 89);
        Assert.Equal(10, shape.ShaftEnd.Y);
    }

    [Fact]
    public void DiagonalArrow_HeadIsSymmetricAroundAxis()
    {
        ArrowShape shape = ArrowGeometry.Compute(new PixelPoint(0, 0), new PixelPoint(30, 40), thicknessPx: 5, renderScale: 1)!.Value;

        Assert.Equal(25, shape.HeadLength, 6);
        Assert.Equal(new PixelPoint(30, 40), shape.Tip);
        double midX = (shape.BaseLeft.X + shape.BaseRight.X) / 2.0;
        double midY = (shape.BaseLeft.Y + shape.BaseRight.Y) / 2.0;
        Assert.InRange(midX, 14.0, 16.0); // 箭头底边中点 ≈ (30,40) - 25*(0.6,0.8) = (15,20)
        Assert.InRange(midY, 19.0, 21.0);
    }

    [Fact]
    public void ShortArrow_ShrinksHeadToAtMost75PercentOfLength()
    {
        ArrowShape shape = ArrowGeometry.Compute(new PixelPoint(0, 0), new PixelPoint(10, 0), thicknessPx: 8, renderScale: 1)!.Value;

        Assert.Equal(7.5, shape.HeadLength, 6);
        Assert.Equal(10, shape.Tip.X);
        Assert.InRange(shape.BaseLeft.X, 2, 3);
    }

    [Fact]
    public void Scale_EnlargesHeadForHighDpi()
    {
        // 150%：线宽 5 DIP × 1.5 = 7.5px，箭头头部 (18 + 7.5×1.4) × 1.5 = 42.75px。
        ArrowShape shape = ArrowGeometry.Compute(new PixelPoint(0, 0), new PixelPoint(200, 0), thicknessPx: 7.5, renderScale: 1.5)!.Value;

        Assert.Equal(42.75, shape.HeadLength, 6);
        Assert.InRange(shape.BaseLeft.Y, 17, 19);
    }

    [Fact]
    public void ZeroLengthArrow_ReturnsNull()
    {
        Assert.Null(ArrowGeometry.Compute(new PixelPoint(5, 5), new PixelPoint(5, 5), 5, 1));
    }
}
