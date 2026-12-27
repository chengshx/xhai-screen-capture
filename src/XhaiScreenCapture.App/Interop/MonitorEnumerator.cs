using System.Runtime.InteropServices;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Interop;

/// <summary>通过 EnumDisplayMonitors 枚举全部显示器（物理像素 + 每屏 DPI）。</summary>
internal static class MonitorEnumerator
{
    public static List<MonitorInfo> Enumerate()
    {
        var monitors = new List<MonitorInfo>();

        NativeMethods.MonitorEnumProc callback = (IntPtr hMonitor, IntPtr hdc, ref NativeMethods.RECT lprcMonitor, IntPtr data) =>
        {
            var info = new NativeMethods.MONITORINFOEX
            {
                cbSize = Marshal.SizeOf<NativeMethods.MONITORINFOEX>(),
                szDevice = string.Empty,
            };

            if (!NativeMethods.GetMonitorInfo(hMonitor, ref info))
            {
                return true;
            }

            uint dpiX = 96;
            uint dpiY = 96;
            try
            {
                if (NativeMethods.GetDpiForMonitor(hMonitor, NativeMethods.MDT_EFFECTIVE_DPI, out uint x, out uint y) == 0 && x > 0 && y > 0)
                {
                    dpiX = x;
                    dpiY = y;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("GetDpiForMonitor 失败，回退到 96 DPI", ex);
            }

            var bounds = PixelRect.FromLtrb(info.rcMonitor.Left, info.rcMonitor.Top, info.rcMonitor.Right, info.rcMonitor.Bottom);
            var work = PixelRect.FromLtrb(info.rcWork.Left, info.rcWork.Top, info.rcWork.Right, info.rcWork.Bottom);
            if (!bounds.IsEmpty)
            {
                monitors.Add(new MonitorInfo(
                    info.szDevice,
                    bounds,
                    work,
                    dpiX,
                    dpiY,
                    (info.dwFlags & NativeMethods.MONITORINFOF_PRIMARY) != 0));
            }

            return true;
        };

        if (!NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero))
        {
            AppLog.Error($"EnumDisplayMonitors 失败 err={Marshal.GetLastWin32Error()}");
        }

        GC.KeepAlive(callback);

        if (monitors.Count == 0)
        {
            // 极端兜底：至少让主屏可截图。
            var fallback = new MonitorInfo("PRIMARY", new PixelRect(0, 0, 1920, 1080), new PixelRect(0, 0, 1920, 1040), 96, 96, true);
            monitors.Add(fallback);
            AppLog.Error("未枚举到显示器，已使用 1920x1080 兜底。");
        }

        // 主屏排在最前，其余按物理位置排序，保证每个会话的顺序稳定。
        return monitors
            .OrderByDescending(m => m.IsPrimary)
            .ThenBy(m => m.Bounds.X)
            .ThenBy(m => m.Bounds.Y)
            .ToList();
    }

    public static void LogMonitors(IReadOnlyList<MonitorInfo> monitors)
    {
        foreach (var m in monitors)
        {
            AppLog.Info($"monitor device={m.DeviceName} bounds=({m.Bounds.X},{m.Bounds.Y},{m.Bounds.Width},{m.Bounds.Height}) dpi={m.DpiX}x{m.DpiY} scale={m.ScaleX:0.##} primary={m.IsPrimary}");
        }
    }
}
