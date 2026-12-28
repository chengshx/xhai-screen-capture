using XhaiScreenCapture.Core.LongCapture;

namespace XhaiScreenCapture.Tests;

internal static class StitchTestImages
{
    public static byte[] MakeDocument(int width, int height, int seed = 1)
    {
        var doc = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = (y * width + x) * 4;
                // 行与行、列与列之间都有明显区别的确定性纹理，并带横向色带，模拟网页文字/图片内容。
                byte b = (byte)((x * 7 + y * 13 + seed * 31) % 256);
                byte g = (byte)(((x / 6) * 37 + y * 3 + (y / 24) * 53 + seed * 17) % 256);
                byte r = (byte)(((y / 10) * 29 + (x / 3) * 11 + y * 5 + seed * 7) % 256);
                doc[i] = b;
                doc[i + 1] = g;
                doc[i + 2] = r;
                doc[i + 3] = 255;
            }
        }

        return doc;
    }

    public static byte[] Slice(byte[] document, int width, int height, int offset)
    {
        var frame = new byte[width * height * 4];
        Buffer.BlockCopy(document, offset * width * 4, frame, 0, frame.Length);
        return frame;
    }

    public static void SetPixel(byte[] pixels, int width, int x, int y, byte r, byte g, byte b)
    {
        int i = (y * width + x) * 4;
        pixels[i] = b;
        pixels[i + 1] = g;
        pixels[i + 2] = r;
        pixels[i + 3] = 255;
    }

    public static void FillRect(byte[] pixels, int width, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        for (int yy = y; yy < y + h; yy++)
        {
            for (int xx = x; xx < x + w; xx++)
            {
                SetPixel(pixels, width, xx, yy, r, g, b);
            }
        }
    }

    public static void FillRows(byte[] pixels, int width, int yStart, int rowCount, byte r, byte g, byte b) =>
        FillRect(pixels, width, 0, yStart, width, rowCount, r, g, b);

    public static byte[] Pixel(byte[] pixels, int width, int x, int y)
    {
        int i = (y * width + x) * 4;
        return new[] { pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3] };
    }
}

public class ScrollStitcherBasicsTests
{
    private const int W = 160;
    private const int H = 120;

    [Fact]
    public void Constructor_StartsWithFirstFrame()
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 2000);
        byte[] first = StitchTestImages.Slice(doc, W, H, 0);

        var stitcher = new ScrollStitcher(first, W, H);

        Assert.Equal(W, stitcher.Width);
        Assert.Equal(H, stitcher.Height);
        Assert.Equal(H, stitcher.TotalHeight);
        Assert.Equal(30000, stitcher.MaxAllowedHeight);
        Assert.Equal(first, stitcher.SnapshotBgra());
        Assert.Equal(first, stitcher.Pixels.ToArray());
    }

    [Fact]
    public void Constructor_ComputesEffectiveMaxHeightFromMaxHeightAndBytes()
    {
        byte[] doc = StitchTestImages.MakeDocument(100, 500);
        byte[] first = StitchTestImages.Slice(doc, 100, 50, 0);

        var limitedByHeight = new ScrollStitcher(first, 100, 50, new ScrollStitchOptions { MaxHeightPx = 400, MaxBytes = 10_000_000 });
        var limitedByBytes = new ScrollStitcher(first, 100, 50, new ScrollStitchOptions { MaxHeightPx = 30000, MaxBytes = 50_000 });

        Assert.Equal(400, limitedByHeight.MaxAllowedHeight);
        Assert.Equal(125, limitedByBytes.MaxAllowedHeight); // 50000 / (100*4) = 125
    }

    [Fact]
    public void Constructor_RejectsInvalidArguments()
    {
        byte[] frame = new byte[16 * 16 * 4];

        Assert.Throws<ArgumentException>(() => new ScrollStitcher(new byte[10], 16, 16));
        Assert.Throws<ArgumentException>(() => new ScrollStitcher(frame, 4, 16));
        Assert.Throws<ArgumentException>(() => new ScrollStitcher(frame, 16, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScrollStitcher(frame, 16, 16, new ScrollStitchOptions { MaxHeightPx = 8 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScrollStitcher(frame, 16, 16, new ScrollStitchOptions { MaxBytes = 100 }));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(30)]
    [InlineData(63)]
    [InlineData(100)]
    public void FindVerticalOffset_FindsShiftBetweenConsecutiveFrames(int shift)
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 2000);
        byte[] previous = StitchTestImages.Slice(doc, W, H, 40);
        byte[] next = StitchTestImages.Slice(doc, W, H, 40 + shift);

        int? offset = ScrollStitcher.FindVerticalOffset(previous, next, W, H);

        Assert.Equal(shift, offset);
    }

    [Fact]
    public void FindVerticalOffset_IdenticalFrames_ReturnsZero()
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 500);
        byte[] frame = StitchTestImages.Slice(doc, W, H, 77);

        Assert.Equal(0, ScrollStitcher.FindVerticalOffset(frame, frame.ToArray(), W, H));
    }

    [Fact]
    public void FindVerticalOffset_UnrelatedOrTooFarFrames_ReturnsNull()
    {
        byte[] docA = StitchTestImages.MakeDocument(W, 1200, seed: 1);
        byte[] docB = StitchTestImages.MakeDocument(W, 1200, seed: 9);
        byte[] prev = StitchTestImages.Slice(docA, W, H, 0);

        // 完全不同的内容
        Assert.Null(ScrollStitcher.FindVerticalOffset(prev, StitchTestImages.Slice(docB, W, H, 0), W, H));

        // 位移超过可匹配的最大范围（重叠行数不足）
        Assert.Null(ScrollStitcher.FindVerticalOffset(prev, StitchTestImages.Slice(docA, W, H, H - 2), W, H));
    }

    [Fact]
    public void FindVerticalOffset_ToleratesSmallCursorOrAnimationBlock()
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 1200);
        byte[] previous = StitchTestImages.Slice(doc, W, H, 20);
        byte[] next = StitchTestImages.Slice(doc, W, H, 20 + 47);

        // 新帧上一个 8×8 的“光标/小动画”块与旧帧不同
        StitchTestImages.FillRect(next, W, 70, 30, 8, 8, 255, 0, 255);

        Assert.Equal(47, ScrollStitcher.FindVerticalOffset(previous, next, W, H));
    }

    [Fact]
    public void FindVerticalOffset_RejectsInvalidArguments()
    {
        byte[] frame = new byte[32 * 20 * 4];

        Assert.Throws<ArgumentException>(() => ScrollStitcher.FindVerticalOffset(frame, frame, 8, 20));
        Assert.Throws<ArgumentException>(() => ScrollStitcher.FindVerticalOffset(frame, new byte[10], 32, 20));
        Assert.Throws<ArgumentException>(() => ScrollStitcher.FindVerticalOffset(frame, frame, 4, 4));
    }

    [Fact]
    public void ComputeMatchRatio_And_AreFramesNearlyEqual()
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 1200);
        byte[] frame = StitchTestImages.Slice(doc, W, H, 30);
        byte[] shifted = StitchTestImages.Slice(doc, W, H, 31);
        byte[] tinyPatch = frame.ToArray();
        StitchTestImages.FillRect(tinyPatch, W, 60, 50, 2, 2, 0, 0, 0);

        Assert.Equal(1.0, ScrollStitcher.ComputeMatchRatio(frame, frame.ToArray(), W, H), 6);
        Assert.True(ScrollStitcher.AreFramesNearlyEqual(frame, frame.ToArray(), W, H));
        Assert.True(ScrollStitcher.AreFramesNearlyEqual(frame, tinyPatch, W, H));
        Assert.False(ScrollStitcher.AreFramesNearlyEqual(frame, shifted, W, H));
        Assert.True(ScrollStitcher.ComputeMatchRatio(frame, shifted, W, H) < 0.9);
    }
}

public class ScrollStitcherAppendTests
{
    private const int W = 160;
    private const int H = 120;

    [Fact]
    public void TryAppend_SequenceOfScrolledFrames_ProducesExactLongImage()
    {
        const int docHeight = 2400;
        byte[] doc = StitchTestImages.MakeDocument(W, docHeight);
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, W, H, 0), W, H);

        int[] offsets = { 40, 95, 160, 230, 300 };
        int expectedTotal = H;
        int previous = 0;
        foreach (int offset in offsets)
        {
            StitchOutcome outcome = stitcher.TryAppend(StitchTestImages.Slice(doc, W, H, offset));

            Assert.Equal(StitchStatus.Appended, outcome.Status);
            Assert.Equal(offset - previous, outcome.Offset);
            expectedTotal += offset - previous;
            Assert.Equal(expectedTotal, outcome.TotalHeight);
            Assert.Equal(expectedTotal, stitcher.TotalHeight);
            previous = offset;
        }

        Assert.Equal(H + 300, expectedTotal);
        byte[] actual = stitcher.SnapshotBgra();
        byte[] expected = new byte[W * expectedTotal * 4];
        Buffer.BlockCopy(doc, 0, expected, 0, expected.Length);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void TryAppend_DuplicateFrame_IsIgnoredWithOffsetZero()
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 1200);
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, W, H, 0), W, H);
        Assert.Equal(StitchStatus.Appended, stitcher.TryAppend(StitchTestImages.Slice(doc, W, H, 50)).Status);
        byte[] before = stitcher.SnapshotBgra();

        // 同一位置再次出现（末尾/滚动到底继续滚动）
        StitchOutcome duplicate = stitcher.TryAppend(StitchTestImages.Slice(doc, W, H, 50));

        Assert.Equal(StitchStatus.Duplicate, duplicate.Status);
        Assert.Equal(0, duplicate.Offset);
        Assert.Equal(H + 50, duplicate.TotalHeight);
        Assert.Equal(before, stitcher.SnapshotBgra());
        Assert.Contains("位移 0", duplicate.Message);

        // 到达页面底部后再滚动：画面不变，仍是 Duplicate
        var bottom = new ScrollStitcher(StitchTestImages.Slice(doc, W, H, 200), W, H);
        StitchOutcome atBottom = bottom.TryAppend(StitchTestImages.Slice(doc, W, H, 200));
        Assert.Equal(StitchStatus.Duplicate, atBottom.Status);
        Assert.Equal(H, bottom.TotalHeight);
    }

    [Fact]
    public void TryAppend_NoOverlap_KeepsExistingResultAndAllowsLaterAppend()
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 1200);
        byte[] other = StitchTestImages.MakeDocument(W, 600, seed: 5);
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, W, H, 0), W, H);
        Assert.Equal(StitchStatus.Appended, stitcher.TryAppend(StitchTestImages.Slice(doc, W, H, 55)).Status);
        byte[] before = stitcher.SnapshotBgra();

        StitchOutcome noOverlap = stitcher.TryAppend(StitchTestImages.Slice(other, W, H, 0));
        Assert.Equal(StitchStatus.NoOverlap, noOverlap.Status);
        Assert.Equal(0, noOverlap.Offset);
        Assert.Equal(H + 55, noOverlap.TotalHeight);
        Assert.Equal(before, stitcher.SnapshotBgra());
        Assert.Contains("未找到重叠区域", noOverlap.Message);

        // 失败不影响后续有效帧
        StitchOutcome later = stitcher.TryAppend(StitchTestImages.Slice(doc, W, H, 130));
        Assert.Equal(StitchStatus.Appended, later.Status);
        Assert.Equal(75, later.Offset);
        Assert.Equal(H + 130, stitcher.TotalHeight);
    }

    [Fact]
    public void TryAppend_InvalidFrame_IsRejectedWithoutChanges()
    {
        byte[] doc = StitchTestImages.MakeDocument(W, 600);
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, W, H, 0), W, H);
        byte[] before = stitcher.SnapshotBgra();

        StitchOutcome tooShort = stitcher.TryAppend(new byte[123]);
        StitchOutcome wrongSize = stitcher.TryAppend(new byte[10 * 10 * 4]);

        Assert.Equal(StitchStatus.InvalidFrame, tooShort.Status);
        Assert.Equal(StitchStatus.InvalidFrame, wrongSize.Status);
        Assert.Equal(H, stitcher.TotalHeight);
        Assert.Equal(before, stitcher.SnapshotBgra());
    }

    [Fact]
    public void TryAppend_StopsAtMaxHeightAndKeepsLastValidResult()
    {
        const int w = 80;
        const int h = 120;
        byte[] doc = StitchTestImages.MakeDocument(w, 1200);
        var options = new ScrollStitchOptions { MaxHeightPx = 140 };
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, w, h, 0), w, h, options);

        Assert.Equal(StitchStatus.Appended, stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 10)).Status); // 130
        byte[] before = stitcher.SnapshotBgra();

        StitchOutcome blocked = stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 30)); // 130 + 20 = 150 > 140

        Assert.Equal(StitchStatus.MaxHeightReached, blocked.Status);
        Assert.Equal(0, blocked.Offset);
        Assert.Equal(130, blocked.TotalHeight);
        Assert.Equal(before, stitcher.SnapshotBgra());
        Assert.Contains("最大高度", blocked.Message);

        // 之后即使到达上限的禁止状态，TryAppend 仍不改变结果
        StitchOutcome again = stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 30));
        Assert.Equal(StitchStatus.MaxHeightReached, again.Status);
        Assert.Equal(130, stitcher.TotalHeight);
    }

    [Fact]
    public void TryAppend_StopsExactlyAtLimit_ThenRejectsFurtherGrowth()
    {
        const int w = 80;
        const int h = 120;
        byte[] doc = StitchTestImages.MakeDocument(w, 1200);
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, w, h, 0), w, h, new ScrollStitchOptions { MaxHeightPx = 140 });

        Assert.Equal(StitchStatus.Appended, stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 20)).Status); // 恰好 140

        StitchOutcome next = stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 40));
        Assert.Equal(StitchStatus.MaxHeightReached, next.Status);
        Assert.Equal(0, next.Offset);
        Assert.Equal(140, stitcher.TotalHeight);
    }

    [Fact]
    public void TryAppend_RespectsByteLimit()
    {
        const int w = 100;
        const int h = 100;
        byte[] doc = StitchTestImages.MakeDocument(w, 1000);
        var options = new ScrollStitchOptions { MaxBytes = 120_000, MaxHeightPx = 30000 };
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, w, h, 0), w, h, options);

        Assert.Equal(300, stitcher.MaxAllowedHeight); // 120000 / (100*4)
        Assert.Equal(StitchStatus.Appended, stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 60)).Status);  // 160
        Assert.Equal(StitchStatus.Appended, stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 140)).Status); // 240
        Assert.Equal(StitchStatus.MaxHeightReached, stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, 220)).Status); // 320 > 300
        Assert.Equal(240, stitcher.TotalHeight);
        Assert.True(stitcher.SnapshotBgra().Length <= 120_000);
    }
}

public class ScrollStitcherRobustnessTests
{
    [Fact]
    public void Stitch_WithStickyHeaderScrollbarBorderAndMovingCursor_StitchesExactContent()
    {
        const int w = 320;
        const int h = 180;
        const int headerRows = 6;
        const int leftBorder = 3;
        const int scrollbarCols = 12;
        byte[] doc = StitchTestImages.MakeDocument(w, 2000);
        int[] offsets = { 0, 45, 100, 150, 210 };

        byte[][] frames = offsets.Select((offset, index) => WrapChromeFrame(doc, w, h, offset, index, headerRows, leftBorder, scrollbarCols)).ToArray();

        // 跳过边缘的参数（自动值）：topSkip=7（覆盖 6 行页头），bottomSkip=6，sideMargin=12（覆盖左右边框与滚动条）
        Assert.Equal(45, ScrollStitcher.FindVerticalOffset(frames[0], frames[1], w, h));
        Assert.Equal(55, ScrollStitcher.FindVerticalOffset(frames[1], frames[2], w, h));
        Assert.Equal(50, ScrollStitcher.FindVerticalOffset(frames[2], frames[3], w, h));
        Assert.Equal(60, ScrollStitcher.FindVerticalOffset(frames[3], frames[4], w, h));

        var stitcher = new ScrollStitcher(frames[0], w, h);
        for (int i = 1; i < frames.Length; i++)
        {
            StitchOutcome outcome = stitcher.TryAppend(frames[i]);
            Assert.Equal(StitchStatus.Appended, outcome.Status);
            Assert.Equal(offsets[i] - offsets[i - 1], outcome.Offset);
        }

        int totalHeight = h + 210;
        Assert.Equal(totalHeight, stitcher.TotalHeight);
        byte[] stitched = stitcher.SnapshotBgra();

        // 初始帧顶部 6 行是固定页头，不应来自文档；从页头下方开始，内容列（避开左右边框/滚动条）应与文档逐像素一致。
        for (int y = headerRows; y < totalHeight; y++)
        {
            for (int x = 20; x < w - 20; x += 3)
            {
                Assert.Equal(StitchTestImages.Pixel(doc, w, x, y), StitchTestImages.Pixel(stitched, w, x, y));
            }
        }

        // 固定页头仍然只出现在最顶部
        Assert.Equal(new byte[] { 0x20, 0x30, 0xE0, 255 }, StitchTestImages.Pixel(stitched, w, 100, 0));
        Assert.Equal(new byte[] { 0x10, 0x40, 0xF0, 255 }, StitchTestImages.Pixel(stitched, w, 100, 5));
    }

    [Fact]
    public void Stitch_ChangingCursorAcrossFrames_DoesNotBreakOffsetDetection()
    {
        byte[] doc = StitchTestImages.MakeDocument(240, 1600);
        int[] offsets = { 0, 50, 110, 180 };
        byte[][] frames = offsets.Select((offset, i) =>
        {
            byte[] frame = StitchTestImages.Slice(doc, 240, 160, offset);
            if (i > 0)
            {
                // 每帧光标位置不同（都位于视口中部，属于会被比对的重叠区域，但不会进入追加的底部条带）
                int cy = 45 + i * 4;
                StitchTestImages.FillRect(frame, 240, 90 + i * 5, cy, 9, 9, 255, 255, 255);
                StitchTestImages.SetPixel(frame, 240, 90 + i * 5, cy, 0, 0, 0);
            }

            return frame;
        }).ToArray();

        var stitcher = new ScrollStitcher(frames[0], 240, 160);
        for (int i = 1; i < frames.Length; i++)
        {
            StitchOutcome outcome = stitcher.TryAppend(frames[i]);
            Assert.Equal(StitchStatus.Appended, outcome.Status);
            Assert.Equal(offsets[i] - offsets[i - 1], outcome.Offset);
        }

        Assert.Equal(160 + 180, stitcher.TotalHeight);
        byte[] stitched = stitcher.SnapshotBgra();
        // 追加的底部条带不含光标修改，与文档一致
        for (int y = 160; y < 340; y += 5)
        {
            for (int x = 30; x < 230; x += 7)
            {
                Assert.Equal(StitchTestImages.Pixel(doc, 240, x, y), StitchTestImages.Pixel(stitched, 240, x, y));
            }
        }
    }

    [Fact]
    public void FindVerticalOffset_WithExplicitSkipOptions_FindsCorrectShift()
    {
        const int w = 200;
        const int h = 150;
        byte[] doc = StitchTestImages.MakeDocument(w, 1200);
        byte[] prev = StitchTestImages.Slice(doc, w, h, 10);
        byte[] next = StitchTestImages.Slice(doc, w, h, 75);
        // 在两帧顶部 20 行放完全不同的固定横幅（粘性页头）；显式要求跳过 24 行
        StitchTestImages.FillRows(prev, w, 0, 20, 10, 200, 30);
        StitchTestImages.FillRows(next, w, 0, 20, 10, 200, 30);
        int? withoutSkip = ScrollStitcher.FindVerticalOffset(prev, next, w, h, new ScrollStitchOptions { TopSkipRows = 0, BottomSkipRows = 0 });
        int? withSkip = ScrollStitcher.FindVerticalOffset(prev, next, w, h, new ScrollStitchOptions { TopSkipRows = 24, BottomSkipRows = 0 });

        Assert.Null(withoutSkip); // 页头 20 行不随滚动移动，不跳过时无法匹配
        Assert.Equal(65, withSkip);
    }

    [Fact]
    public void Stitch_MoreThanTwentyFrames_StaysLinearAndCorrect()
    {
        const int w = 120;
        const int h = 80;
        byte[] doc = StitchTestImages.MakeDocument(w, 3000);
        var stitcher = new ScrollStitcher(StitchTestImages.Slice(doc, w, h, 0), w, h);
        int offset = 0;
        for (int i = 0; i < 25; i++)
        {
            offset += 31;
            StitchOutcome outcome = stitcher.TryAppend(StitchTestImages.Slice(doc, w, h, offset));
            Assert.Equal(StitchStatus.Appended, outcome.Status);
            Assert.Equal(31, outcome.Offset);
        }

        Assert.Equal(h + 25 * 31, stitcher.TotalHeight);
        byte[] stitched = stitcher.SnapshotBgra();
        byte[] expected = new byte[stitched.Length];
        Buffer.BlockCopy(doc, 0, expected, 0, expected.Length);
        Assert.Equal(expected, stitched);
    }

    private static byte[] WrapChromeFrame(byte[] doc, int w, int h, int offset, int frameIndex, int headerRows, int leftBorder, int scrollbarCols)
    {
        byte[] frame = StitchTestImages.Slice(doc, w, h, offset);

        // 固定页头（6 行，不随滚动变化）
        StitchTestImages.FillRows(frame, w, 0, headerRows, 0xE0, 0x30, 0x20);
        StitchTestImages.FillRows(frame, w, headerRows - 1, 1, 0xF0, 0x40, 0x10);

        // 左/右窗口边框（前 3 列与最后 3 列）
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < leftBorder; x++)
            {
                StitchTestImages.SetPixel(frame, w, x, y, 40, 40, 40);
                StitchTestImages.SetPixel(frame, w, w - 1 - x, y, 40, 40, 40);
            }
        }

        // 右侧滚动条：轨道 + 随滚动位置变化的滑块（位于右侧 scrollbarCols 列内）
        int trackLeft = w - scrollbarCols;
        StitchTestImages.FillRect(frame, w, trackLeft, 0, scrollbarCols, h, 245, 245, 245);
        int thumbHeight = 30;
        int thumbTop = 8 + frameIndex * 17;
        StitchTestImages.FillRect(frame, w, trackLeft + 2, thumbTop, scrollbarCols - 4, thumbHeight, 120, 120, 130);

        // 帧索引水印放在左上页头内，随帧变化但不参与匹配
        StitchTestImages.SetPixel(frame, w, 10 + frameIndex, 2, 255, 255, 255);

        return frame;
    }
}
