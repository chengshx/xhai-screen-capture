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
    private readonly Action<BitmapSource>? _onPngSaved;
    private int _nextId;

    public PinManager(Func<string?> saveDirectoryProvider, Func<string?>? fileNameTemplateProvider = null, Action<BitmapSource>? onPngSaved = null)
    {
        _saveDirectoryProvider = saveDirectoryProvider;
        _fileNameTemplateProvider = fileNameTemplateProvider;
        _onPngSaved = onPngSaved;
    }

    public int Count => _pins.Count;

    public IReadOnlyList<PinWindow> Pins => _pins;

    public PinWindow ShowPin(BitmapSource image, PixelRect originRect)
    {
        int id = ++_nextId;
        var window = new PinWindow(id, image, originRect, _saveDirectoryProvider, _fileNameTemplateProvider, _onPngSaved);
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

    /// <summary>v0.14：截图冻结前临时隐藏全部贴图窗口（返回本次实际由显示变为隐藏的数量）。</summary>
    public int HideAllForCapture()
    {
        int changed = 0;
        foreach (PinWindow pin in _pins)
        {
            try
            {
                if (pin.SetHiddenForCapture(true))
                {
                    changed++;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error($"pin hide failed id={pin.PinId}", ex);
            }
        }

        AppLog.Info($"pins hidden count={changed} total={_pins.Count}");
        return changed;
    }

    /// <summary>v0.14：截图会话结束/全屏截图完成后恢复显示此前隐藏的贴图窗口（不激活）。</summary>
    public int RestoreAfterCapture()
    {
        int changed = 0;
        foreach (PinWindow pin in _pins)
        {
            try
            {
                if (pin.SetHiddenForCapture(false))
                {
                    changed++;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error($"pin restore failed id={pin.PinId}", ex);
            }
        }

        AppLog.Info($"pins restored count={changed} total={_pins.Count}");
        return changed;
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
