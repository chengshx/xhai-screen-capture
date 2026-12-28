using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XhaiScreenCapture.App.Ui;

/// <summary>从程序集内嵌的 Assets/app.ico 读取指定尺寸的图标帧；找不到资源或解码失败时返回 null（界面自行回退）。</summary>
internal static class AppIcon
{
    private static readonly Dictionary<int, BitmapFrame?> Cache = new();
    private static readonly Uri ResourceUri = new("pack://application:,,,/Assets/app.ico", UriKind.Absolute);
    private static bool _failed;

    public static BitmapSource? Get(int preferredSize)
    {
        if (Cache.TryGetValue(preferredSize, out BitmapFrame? cached))
        {
            return cached;
        }

        BitmapFrame? frame = Load(preferredSize);
        Cache[preferredSize] = frame;
        return frame;
    }

    public static Image? CreateImage(double size)
    {
        BitmapSource? source = Get((int)Math.Round(size));
        if (source is null)
        {
            return null;
        }

        return new Image
        {
            Source = source,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true,
        };
    }

    private static BitmapFrame? Load(int preferredSize)
    {
        if (_failed)
        {
            return null;
        }

        try
        {
            var resource = Application.GetResourceStream(ResourceUri);
            if (resource is null)
            {
                _failed = true;
                return null;
            }

            using Stream stream = resource.Stream;
            var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapFrame? best = null;
            int bestDistance = int.MaxValue;
            foreach (BitmapFrame frame in decoder.Frames)
            {
                int width = frame.PixelWidth;
                // 优先选不小于目标尺寸的最小帧，其次选最大帧，避免小尺寸模糊。
                int distance = width >= preferredSize ? width - preferredSize : 1000 + (preferredSize - width);
                if (distance < bestDistance)
                {
                    best = frame;
                    bestDistance = distance;
                }
            }

            if (best is null)
            {
                _failed = true;
                return null;
            }

            if (!best.IsFrozen)
            {
                best.Freeze();
            }

            return best;
        }
        catch
        {
            _failed = true;
            return null;
        }
    }
}
