using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Pinning;

/// <summary>管理全部贴图窗口：多张贴图独立共存，关闭即从列表移除并释放引用。</summary>
internal sealed class PinManager
{
    private readonly List<PinWindow> _pins = new();
    private readonly Func<string?> _saveDirectoryProvider;
    private readonly Func<string?>? _fileNameTemplateProvider;
    private int _nextId;

    public PinManager(Func<string?> saveDirectoryProvider, Func<string?>? fileNameTemplateProvider = null)
    {
        _saveDirectoryProvider = saveDirectoryProvider;
        _fileNameTemplateProvider = fileNameTemplateProvider;
    }

    public int Count => _pins.Count;

    public IReadOnlyList<PinWindow> Pins => _pins;

    public PinWindow ShowPin(BitmapSource image, PixelRect originRect)
    {
        int id = ++_nextId;
        var window = new PinWindow(id, image, originRect, _saveDirectoryProvider, _fileNameTemplateProvider);
        window.Closed += (_, _) =>
        {
            _pins.Remove(window);
            AppLog.Info($"pin closed id={id} remaining={_pins.Count}");
        };

        _pins.Add(window);
        window.Show();
        AppLog.Info($"pin created id={id} bounds=({originRect.X},{originRect.Y},{originRect.Width},{originRect.Height}) image={image.PixelWidth}x{image.PixelHeight} count={_pins.Count}");
        return window;
    }

    public void CloseAll()
    {
        foreach (PinWindow pin in _pins.ToArray())
        {
            try
            {
                pin.Close();
            }
            catch (Exception ex)
            {
                AppLog.Error("pin close failed", ex);
            }
        }

        _pins.Clear();
    }
}
