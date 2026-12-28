using System.Runtime.InteropServices;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Capture;

/// <summary>
/// 实时截取屏幕上任意物理矩形区域（长截图滚动后的新帧）。
/// 只使用 SRCCOPY，不使用 CAPTUREBLT：分层窗口（长截图的透明提示框/HUD、贴图）不会进入画面。
/// </summary>
internal static class RegionCapturer
{
    public static byte[]? CaptureBgra(PixelRect region)
    {
        int width = region.Width;
        int height = region.Height;
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        var buffer = new byte[width * height * 4];
        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
        {
            AppLog.Error("RegionCapturer: GetDC(NULL) 失败");
            return null;
        }

        IntPtr memDc = IntPtr.Zero;
        IntPtr dib = IntPtr.Zero;
        IntPtr oldObject = IntPtr.Zero;
        try
        {
            memDc = NativeMethods.CreateCompatibleDC(screenDc);
            if (memDc == IntPtr.Zero)
            {
                AppLog.Error($"RegionCapturer: CreateCompatibleDC 失败 err={Marshal.GetLastWin32Error()}");
                return null;
            }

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

            dib = NativeMethods.CreateDIBSection(screenDc, ref bmi, NativeMethods.DIB_RGB_COLORS, out IntPtr bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero)
            {
                AppLog.Error($"RegionCapturer: CreateDIBSection 失败 err={Marshal.GetLastWin32Error()}");
                return null;
            }

            oldObject = NativeMethods.SelectObject(memDc, dib);
            bool ok = NativeMethods.BitBlt(memDc, 0, 0, width, height, screenDc, region.X, region.Y, NativeMethods.SRCCOPY);
            if (!ok)
            {
                AppLog.Error($"RegionCapturer: BitBlt 失败 err={Marshal.GetLastWin32Error()}");
                return null;
            }

            Marshal.Copy(bits, buffer, 0, buffer.Length);
            return buffer;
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
}
