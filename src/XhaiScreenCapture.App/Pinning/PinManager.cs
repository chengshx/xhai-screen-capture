using System.IO;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Pinning;

namespace XhaiScreenCapture.App.Pinning;

/// <summary>
/// 管理全部贴图窗口：多张贴图独立共存，关闭即从列表移除并释放引用。
/// v0.17：支持退出持久化（当前图像 PNG + 位置/缩放/透明度）与启动恢复、批量取消鼠标穿透、OCR 语言提供器。
/// </summary>
internal sealed class PinManager
{
    private readonly List<PinWindow> _pins = new();
    private readonly Func<string?> _saveDirectoryProvider;
    private readonly Func<string?>? _fileNameTemplateProvider;
    private readonly Action<BitmapSource>? _onPngSaved;
    private readonly Action<BitmapSource, string>? _onFileSaved;
    private readonly Func<OcrLanguageMode> _ocrLanguageProvider;
    private readonly Func<SaveFormat> _saveFormatProvider;
    private readonly Func<ImageQuality> _imageQualityProvider;
    private int _nextId;

    public PinManager(
        Func<string?> saveDirectoryProvider,
        Func<string?>? fileNameTemplateProvider = null,
        Action<BitmapSource>? onPngSaved = null,
        Func<OcrLanguageMode>? ocrLanguageProvider = null,
        Func<SaveFormat>? saveFormatProvider = null,
        Func<ImageQuality>? imageQualityProvider = null,
        Action<BitmapSource, string>? onFileSaved = null)
    {
        _saveDirectoryProvider = saveDirectoryProvider;
        _fileNameTemplateProvider = fileNameTemplateProvider;
        _onPngSaved = onPngSaved;
        _onFileSaved = onFileSaved;
        _ocrLanguageProvider = ocrLanguageProvider ?? (() => OcrLanguageMode.Auto);
        _saveFormatProvider = saveFormatProvider ?? (() => SaveFormat.Png);
        _imageQualityProvider = imageQualityProvider ?? (() => ImageQuality.Medium);
    }

    public int Count => _pins.Count;

    public IReadOnlyList<PinWindow> Pins => _pins;

    public int ClickThroughCount => _pins.Count(pin => pin.IsClickThrough);

    public PinWindow ShowPin(BitmapSource image, PixelRect originRect)
    {
        int id = ++_nextId;
        PinWindow window = CreatePinWindow(id, image, originRect, zoom: 1.0, opacity: PinZoom.DefaultOpacity);
        AppLog.Info($"pin created id={id} bounds=({originRect.X},{originRect.Y},{originRect.Width},{originRect.Height}) image={image.PixelWidth}x{image.PixelHeight} count={_pins.Count}");
        return window;
    }

    private PinWindow CreatePinWindow(int id, BitmapSource image, PixelRect bounds, double zoom, double opacity)
    {
        var window = new PinWindow(id, image, bounds, _saveDirectoryProvider, _fileNameTemplateProvider, _onPngSaved, _ocrLanguageProvider, _saveFormatProvider, _imageQualityProvider, zoom, opacity, _onFileSaved);
        window.Closed += (_, _) =>
        {
            _pins.Remove(window);
            AppLog.Info($"pin closed id={id} remaining={_pins.Count}");
        };

        _pins.Add(window);
        window.Show();
        return window;
    }

    /// <summary>
    /// v0.17 从持久化存储恢复贴图（保持保存的位置/缩放/透明度与变换后图像）；索引损坏/缺图/坏图跳过并记录日志。
    /// </summary>
    public int RestoreFromStore(PinStateStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        PinStoreLoadResult load;
        try
        {
            load = store.Load();
        }
        catch (Exception ex)
        {
            AppLog.Error("pins restore load failed", ex);
            return 0;
        }

        foreach (string warning in load.Warnings)
        {
            AppLog.Info($"pins restore warning: {warning}");
        }

        int restored = 0;
        foreach (PinRestoredRecord record in load.Pins)
        {
            try
            {
                BitmapSource? image = DecodePng(record.PngBytes);
                if (image is null)
                {
                    AppLog.Info($"pins restore skipped id={record.Id} file={record.File} reason=decode-failed");
                    continue;
                }

                int id = record.Id;
                if (id <= 0 || _pins.Any(pin => pin.PinId == id))
                {
                    id = ++_nextId;
                }

                if (id > _nextId)
                {
                    _nextId = id;
                }

                PinWindow window = CreatePinWindow(id, image, record.Bounds, record.Zoom, record.Opacity);
                restored++;
                AppLog.Info($"pin restored id={id} file={record.File} bounds=({record.Bounds.X},{record.Bounds.Y},{record.Bounds.Width},{record.Bounds.Height}) zoom={record.Zoom:0.##} opacity={record.Opacity:0.##} image={image.PixelWidth}x{image.PixelHeight}");
            }
            catch (Exception ex)
            {
                AppLog.Error($"pins restore failed id={record.Id} file={record.File}", ex);
            }
        }

        AppLog.Info($"pins restored-from-store count={restored} available={load.Pins.Count} warnings={load.Warnings.Count} dir=\"{store.DirectoryPath}\"");
        return restored;
    }

    /// <summary>v0.17 退出时保存仍存在的贴图（当前变换后图像 PNG + 位置/缩放/透明度）；无贴图时写入空索引并清理旧文件。</summary>
    public void SaveToStore(PinStateStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        var snapshots = new List<PinSnapshot>();
        foreach (PinWindow pin in _pins.ToArray())
        {
            try
            {
                byte[] png = PngWriter.EncodeToBytes(pin.CurrentImage);
                snapshots.Add(new PinSnapshot(pin.PinId, pin.Bounds, pin.Zoom, pin.PinOpacity, png));
            }
            catch (Exception ex)
            {
                AppLog.Error($"pins save encode failed id={pin.PinId}", ex);
            }
        }

        try
        {
            store.Save(snapshots);
            AppLog.Info($"pins saved count={snapshots.Count} dir=\"{store.DirectoryPath}\"");
        }
        catch (Exception ex)
        {
            AppLog.Error("pins save failed", ex);
        }
    }

    public void ClearStore(PinStateStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        try
        {
            store.Clear();
            AppLog.Info($"pins store cleared dir=\"{store.DirectoryPath}\"");
        }
        catch (Exception ex)
        {
            AppLog.Error("pins store clear failed", ex);
        }
    }

    /// <summary>v0.17 托盘「取消贴图鼠标穿透」：恢复全部贴图交互（不持久化穿透状态）。</summary>
    public int DisableAllClickThrough(string reason)
    {
        int changed = 0;
        foreach (PinWindow pin in _pins.ToArray())
        {
            try
            {
                if (pin.SetClickThrough(false))
                {
                    changed++;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error($"pin cancel click-through failed id={pin.PinId}", ex);
            }
        }

        AppLog.Info($"pins click-through canceled changed={changed} total={_pins.Count} reason={reason}");
        return changed;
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

    private static BitmapSource? DecodePng(byte[] pngBytes)
    {
        if (pngBytes is null || pngBytes.Length == 0)
        {
            return null;
        }

        using var stream = new MemoryStream(pngBytes, writable: false);
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count == 0)
        {
            return null;
        }

        BitmapSource frame = decoder.Frames[0];
        if (!frame.IsFrozen)
        {
            frame.Freeze();
        }

        return frame;
    }
}
