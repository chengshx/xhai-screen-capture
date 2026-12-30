using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.PixelFormats;
using XhaiScreenCapture.Core.Gif;

namespace XhaiScreenCapture.App.Gif;

/// <summary>
/// v0.22：GIF 动图编码（SixLabors.ImageSharp，已有依赖零新增 NuGet）：
/// 逐帧写入 Bgra32 像素与实际厘秒延迟，无限循环播放（RepeatCount=0），每帧独立调色板保证颜色稳定。
/// </summary>
internal static class GifEncoderService
{
    public static byte[] Encode(IReadOnlyList<GifTimedFrame> frames, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if (frames.Count == 0)
        {
            throw new ArgumentException("至少需要一帧才能编码 GIF。", nameof(frames));
        }

        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "GIF 尺寸必须大于 0。");
        }

        int expected = checked(width * height * 4);
        foreach (GifTimedFrame frame in frames)
        {
            if (frame is null || frame.Bgra is null || frame.Bgra.Length != expected)
            {
                throw new ArgumentException("GIF 帧像素尺寸与输出尺寸不一致。", nameof(frames));
            }
        }

        using var gif = Image.LoadPixelData<Bgra32>(frames[0].Bgra, width, height);
        GifMetadata gifMetadata = gif.Metadata.GetGifMetadata();
        gifMetadata.RepeatCount = 0; // 0 = 无限循环
        gifMetadata.ColorTableMode = GifColorTableMode.Local;
        GifFrameMetadata rootFrameMetadata = gif.Frames.RootFrame.Metadata.GetGifMetadata();
        rootFrameMetadata.FrameDelay = Math.Max(GifRecordingRules.MinDelayCentiseconds, frames[0].DelayCentiseconds);
        rootFrameMetadata.DisposalMethod = GifDisposalMethod.NotDispose;

        for (int i = 1; i < frames.Count; i++)
        {
            using Image<Bgra32> frameImage = Image.LoadPixelData<Bgra32>(frames[i].Bgra, width, height);
            GifFrameMetadata frameMetadata = frameImage.Frames.RootFrame.Metadata.GetGifMetadata();
            frameMetadata.FrameDelay = Math.Max(GifRecordingRules.MinDelayCentiseconds, frames[i].DelayCentiseconds);
            frameMetadata.DisposalMethod = GifDisposalMethod.NotDispose;
            frameMetadata.ColorTableMode = GifColorTableMode.Local;
            gif.Frames.AddFrame(frameImage.Frames.RootFrame);
        }

        using var stream = new MemoryStream();
        gif.Save(stream, new GifEncoder { ColorTableMode = GifColorTableMode.Local });
        return stream.ToArray();
    }

    public static BitmapSource CreateFrameBitmap(byte[] bgra, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(bgra);
        if (width <= 0 || height <= 0 || bgra.Length < width * height * 4)
        {
            throw new ArgumentException("帧像素数据与尺寸不一致。", nameof(bgra));
        }

        BitmapSource bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, bgra, width * 4);
        bitmap.Freeze();
        return bitmap;
    }
}
