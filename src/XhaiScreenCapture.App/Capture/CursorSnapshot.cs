using System.Runtime.InteropServices;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Capture;

/// <summary>
/// v0.14：冻结帧捕获时的当前鼠标指针快照（形状句柄 + 屏幕坐标 + 热点）。
/// 用 GetCursorInfo/GetIconInfo 取得真实光标与热点，再用 DrawIconEx 画入每个显示器的 DIB
/// （在 BitBlt 之后、复制像素缓冲区之前），使冻结帧/预览/复制/保存/贴图统一包含指针。
/// 任何一步失败只记录日志并返回空，不影响正常截图。
/// </summary>
internal sealed class CursorSnapshot
{
    private CursorSnapshot(IntPtr handle, PixelPoint position, int hotspotX, int hotspotY)
    {
        Handle = handle;
        Position = position;
        HotspotX = hotspotX;
        HotspotY = hotspotY;
    }

    public IntPtr Handle { get; }

    public PixelPoint Position { get; }

    public int HotspotX { get; }

    public int HotspotY { get; }

    /// <summary>读取当前全局光标；光标隐藏/获取失败时返回 null（调用方优雅回退，不绘制指针）。</summary>
    public static CursorSnapshot? Capture()
    {
        try
        {
            var info = new NativeMethods.CURSORINFO
            {
                cbSize = Marshal.SizeOf<NativeMethods.CURSORINFO>(),
            };
            if (!NativeMethods.GetCursorInfo(ref info))
            {
                int error = Marshal.GetLastWin32Error();
                AppLog.Error($"cursor capture failed step=GetCursorInfo err={error}");
                return null;
            }

            if ((info.flags & NativeMethods.CURSOR_SHOWING) == 0 || info.hCursor == IntPtr.Zero)
            {
                AppLog.Info($"cursor-included=false reason=hidden flags=0x{info.flags:X}");
                return null;
            }

            int hotspotX = 0;
            int hotspotY = 0;
            if (NativeMethods.GetIconInfo(info.hCursor, out NativeMethods.ICONINFO iconInfo))
            {
                hotspotX = (int)iconInfo.xHotspot;
                hotspotY = (int)iconInfo.yHotspot;
                if (iconInfo.hbmColor != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(iconInfo.hbmColor);
                }

                if (iconInfo.hbmMask != IntPtr.Zero)
                {
                    NativeMethods.DeleteObject(iconInfo.hbmMask);
                }
            }
            else
            {
                AppLog.Error($"cursor hotspot unavailable err={Marshal.GetLastWin32Error()}");
            }

            return new CursorSnapshot(
                info.hCursor,
                new PixelPoint(info.ptScreenPos.X, info.ptScreenPos.Y),
                hotspotX,
                hotspotY);
        }
        catch (Exception ex)
        {
            AppLog.Error("cursor capture failed", ex);
            return null;
        }
    }

    /// <summary>把指针画入指定显示器的内存 DC（坐标换算为该显示器局部物理像素）；返回是否实际绘制。</summary>
    public bool TryDraw(IntPtr hdc, PixelRect monitorBounds)
    {
        if (Handle == IntPtr.Zero || hdc == IntPtr.Zero)
        {
            return false;
        }

        // 光标属于鼠标所在显示器（多个显示器时只画一次，避免在每个屏都出现一个指针）。
        if (Position.X < monitorBounds.Left || Position.X >= monitorBounds.Right ||
            Position.Y < monitorBounds.Top || Position.Y >= monitorBounds.Bottom)
        {
            return false;
        }

        int x = Position.X - HotspotX - monitorBounds.X;
        int y = Position.Y - HotspotY - monitorBounds.Y;
        try
        {
            Marshal.SetLastPInvokeError(0);
            bool ok = NativeMethods.DrawIconEx(hdc, x, y, Handle, 0, 0, 0, IntPtr.Zero, NativeMethods.DI_NORMAL);
            int error = ok ? 0 : Marshal.GetLastWin32Error();
            AppLog.Info($"cursor-included=true position=({Position.X},{Position.Y}) hotspot=({HotspotX},{HotspotY}) monitor={monitorBounds.Width}x{monitorBounds.Height} drawAt=({x},{y}) ok={ok} err={error}");
            return ok;
        }
        catch (Exception ex)
        {
            AppLog.Error("cursor draw failed", ex);
            return false;
        }
    }
}
