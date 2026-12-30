using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Capture;

/// <summary>
/// 用 GDI BitBlt 从屏幕 DC 复制每个显示器的物理像素到 32bpp 顶朝下 DIB。
/// 进程已声明 PerMonitorV2，因此 BitBlt 坐标与缓冲区都是真实物理像素。
/// </summary>
internal static class ScreenCapturer
{
    public static List<FrozenFrame> CaptureAll(IReadOnlyList<MonitorInfo> monitors, bool includeCursor = false)
    {
        CursorSnapshot? cursor = includeCursor ? CursorSnapshot.Capture() : null;
        if (includeCursor && cursor is null)
        {
            AppLog.Info("cursor-included=false reason=snapshot-unavailable");
        }

        var frames = new List<FrozenFrame>(monitors.Count);
        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
        {
            AppLog.Error("GetDC(NULL) 返回空，使用黑色占位帧。");
            foreach (var monitor in monitors)
            {
                frames.Add(CreateEmptyFrame(monitor));
            }

            return frames;
        }

        try
        {
            foreach (var monitor in monitors)
            {
                frames.Add(CaptureMonitor(screenDc, monitor, cursor));
            }
        }
        finally
        {
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }

        return frames;
    }

    private static FrozenFrame CaptureMonitor(IntPtr screenDc, MonitorInfo monitor, CursorSnapshot? cursor)
    {
        int width = monitor.Bounds.Width;
        int height = monitor.Bounds.Height;
        byte[] buffer = new byte[width * height * 4];

        var bmi = new NativeMethods.BITMAPINFO
        {
            bmiHeader = new NativeMethods.BITMAPINFOHEADER
            {
                biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                biWidth = width,
                biHeight = -height, // 顶朝下，与 WPF 位图行序一致
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0, // BI_RGB
                biSizeImage = (uint)(width * height * 4),
            },
        };

        IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
        IntPtr dib = IntPtr.Zero;
        IntPtr oldObject = IntPtr.Zero;
        bool captured = false;

        try
        {
            if (memDc == IntPtr.Zero)
            {
                AppLog.Error($"CreateCompatibleDC 失败 err={Marshal.GetLastWin32Error()}");
                return CreateEmptyFrame(monitor);
            }

            dib = NativeMethods.CreateDIBSection(screenDc, ref bmi, NativeMethods.DIB_RGB_COLORS, out IntPtr bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero)
            {
                AppLog.Error($"CreateDIBSection 失败 err={Marshal.GetLastWin32Error()}");
                return CreateEmptyFrame(monitor);
            }

            oldObject = NativeMethods.SelectObject(memDc, dib);

            captured = NativeMethods.BitBlt(
                memDc, 0, 0, width, height,
                screenDc, monitor.Bounds.X, monitor.Bounds.Y,
                NativeMethods.SRCCOPY | NativeMethods.CAPTUREBLT);

            if (!captured)
            {
                // 某些远程桌面/虚拟显示环境不支持 CAPTUREBLT，退回普通 SRCCOPY 再试一次。
                captured = NativeMethods.BitBlt(
                    memDc, 0, 0, width, height,
                    screenDc, monitor.Bounds.X, monitor.Bounds.Y,
                    NativeMethods.SRCCOPY);
            }

            if (!captured)
            {
                AppLog.Error($"BitBlt 失败 monitor={monitor.DeviceName} err={Marshal.GetLastWin32Error()}");
                return CreateEmptyFrame(monitor);
            }

            // v0.14：冻结帧包含指针（在当前显示器 DIB 上绘制当前光标形状/热点；失败不影响截图）。
            if (cursor is not null)
            {
                cursor.TryDraw(memDc, monitor.Bounds);
            }

            Marshal.Copy(bits, buffer, 0, buffer.Length);
        }
        finally
        {
            if (oldObject != IntPtr.Zero)
            {
                NativeMethods.SelectObject(memDc, oldObject);
            }

            if (dib != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(dib);
            }

            if (memDc != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(memDc);
            }
        }

        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, buffer, width * 4);
        bitmap.Freeze();
        return new FrozenFrame(monitor.Bounds, buffer, bitmap, captured: true);
    }

    /// <summary>
    /// v0.22：按全局物理像素矩形实时抓取区域画面（GDI BitBlt；可选在帧内绘制当前鼠标指针）。
    /// 成功返回顶朝下 32bpp BGRA 像素（alpha 归一为 255），失败返回 false 并记录日志。
    /// </summary>
    public static bool TryCaptureRegion(PixelRect region, bool includeCursor, out byte[] bgra)
    {
        bgra = Array.Empty<byte>();
        if (region.Width <= 0 || region.Height <= 0)
        {
            return false;
        }

        CursorSnapshot? cursor = includeCursor ? CursorSnapshot.Capture() : null;
        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
        {
            AppLog.Error($"gif-capture GetDC(NULL) failed err={Marshal.GetLastWin32Error()}");
            return false;
        }

        int width = region.Width;
        int height = region.Height;
        byte[] buffer = new byte[width * height * 4];
        var bmi = new NativeMethods.BITMAPINFO
        {
            bmiHeader = new NativeMethods.BITMAPINFOHEADER
            {
                biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                biWidth = width,
                biHeight = -height,
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0,
                biSizeImage = (uint)(width * height * 4),
            },
        };

        IntPtr memDc = IntPtr.Zero;
        IntPtr dib = IntPtr.Zero;
        IntPtr oldObject = IntPtr.Zero;
        try
        {
            memDc = NativeMethods.CreateCompatibleDC(screenDc);
            if (memDc == IntPtr.Zero)
            {
                AppLog.Error($"gif-capture CreateCompatibleDC failed err={Marshal.GetLastWin32Error()}");
                return false;
            }

            dib = NativeMethods.CreateDIBSection(screenDc, ref bmi, NativeMethods.DIB_RGB_COLORS, out IntPtr bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero)
            {
                AppLog.Error($"gif-capture CreateDIBSection failed err={Marshal.GetLastWin32Error()}");
                return false;
            }

            oldObject = NativeMethods.SelectObject(memDc, dib);
            bool captured = NativeMethods.BitBlt(
                memDc, 0, 0, width, height,
                screenDc, region.X, region.Y,
                NativeMethods.SRCCOPY | NativeMethods.CAPTUREBLT);
            if (!captured)
            {
                captured = NativeMethods.BitBlt(
                    memDc, 0, 0, width, height,
                    screenDc, region.X, region.Y,
                    NativeMethods.SRCCOPY);
            }

            if (!captured)
            {
                AppLog.Error($"gif-capture BitBlt failed region=({region.X},{region.Y},{width},{height}) err={Marshal.GetLastWin32Error()}");
                return false;
            }

            cursor?.TryDraw(memDc, region);
            Marshal.Copy(bits, buffer, 0, buffer.Length);
            for (int i = 3; i < buffer.Length; i += 4)
            {
                buffer[i] = 255;
            }

            bgra = buffer;
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Error("gif-capture region failed", ex);
            return false;
        }
        finally
        {
            if (oldObject != IntPtr.Zero)
            {
                NativeMethods.SelectObject(memDc, oldObject);
            }

            if (dib != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(dib);
            }

            if (memDc != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(memDc);
            }

            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    private static FrozenFrame CreateEmptyFrame(MonitorInfo monitor)
    {
        int width = monitor.Bounds.Width;
        int height = monitor.Bounds.Height;
        byte[] buffer = new byte[width * height * 4];
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, buffer, width * 4);
        bitmap.Freeze();
        return new FrozenFrame(monitor.Bounds, buffer, bitmap, captured: false);
    }
}
