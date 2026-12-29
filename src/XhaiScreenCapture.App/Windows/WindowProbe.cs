using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.App.Windows;

public readonly record struct WindowTarget(IntPtr Handle, PixelRect Bounds, string ClassName);

/// <summary>
/// 识别鼠标下方的普通应用窗口。
/// 覆盖层显示后，WindowFromPoint 会命中本进程的全屏置顶覆盖窗口；此时沿 Z 序用 EnumWindows
/// 跳过本进程窗口找到下方第一个真实窗口。窗口边框优先取 DWM 扩展边框（DWMWA_EXTENDED_FRAME_BOUNDS）。
/// 桌面/Shell 窗口返回 null，由调用方回退到显示器范围。
/// </summary>
internal static class WindowProbe
{
    private static readonly HashSet<string> ShellClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow",
        "MultitaskingViewFrame",
        "ForegroundStaging",
        "XamlExplorerHostIslandWindow",
        "ApplicationManager_ImmersiveShellWindow",
        "NotifyIconOverflowWindow",
        "TopLevelWindowForOverflowXamlIsland",
        "TaskListThumbnailWnd",
        "EdgeUiInputTopWndClass",
    };

    public static bool IsShellClass(string className) => ShellClasses.Contains(className);

    /// <summary>v0.18：读取窗口标题与关联进程名（取不到返回空串；供文件名模板 {window}/{app} 使用）。</summary>
    public static (string Title, string App) GetWindowIdentity(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return (string.Empty, string.Empty);
        }

        string title = string.Empty;
        try
        {
            var builder = new StringBuilder(512);
            int length = NativeMethods.GetWindowText(handle, builder, builder.Capacity);
            if (length > 0)
            {
                title = builder.ToString(0, Math.Min(length, builder.Length));
            }
        }
        catch
        {
            title = string.Empty;
        }

        string app = string.Empty;
        try
        {
            NativeMethods.GetWindowThreadProcessId(handle, out uint pid);
            if (pid != 0)
            {
                using Process process = Process.GetProcessById((int)pid);
                app = process.ProcessName;
            }
        }
        catch
        {
            app = string.Empty;
        }

        return (title, app);
    }

    /// <summary>返回鼠标下的应用窗口；桌面/Shell 或无合适窗口时返回 null（回退显示器范围）。</summary>
    public static WindowTarget? FindWindowAt(PixelPoint point, uint ownProcessId)
    {
        // 1) 常规路径：WindowFromPoint → GA_ROOT。
        IntPtr hit = NativeMethods.WindowFromPoint(new NativeMethods.POINT { X = point.X, Y = point.Y });
        if (hit != IntPtr.Zero)
        {
            IntPtr root = NativeMethods.GetAncestor(hit, NativeMethods.GA_ROOT);
            if (root == IntPtr.Zero)
            {
                root = hit;
            }

            uint rootPid = GetProcessId(root);
            if (rootPid != ownProcessId)
            {
                if (IsShellOrDesktop(root, out _))
                {
                    return null;
                }

                if (TryGetCandidate(root, ownProcessId, out var target))
                {
                    return target;
                }

                return null;
            }
        }

        // 2) 覆盖层自身挡住鼠标时的回退：按 Z 序（从上到下）寻找第一个包含该点、非本进程的可见顶层窗口。
        WindowTarget? found = null;
        bool shellHit = false;
        NativeMethods.EnumWindowsProc callback = (IntPtr hwnd, IntPtr lParam) =>
        {
            if (GetProcessId(hwnd) == ownProcessId) return true;
            if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd)) return true;
            if (IsCloaked(hwnd)) return true;
            if (!TryGetFrameBounds(hwnd, out PixelRect bounds)) return true;
            if (!bounds.Contains(point)) return true;

            string className = GetClassName(hwnd);
            if (IsShellOrDesktop(hwnd, className))
            {
                // 该点最上层是任务栏/桌面等 Shell 窗口：按要求回退到显示器范围，而不是继续去找 Shell 背后的窗口。
                shellHit = true;
                return false;
            }

            long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0) return true;
            if ((exStyle & NativeMethods.WS_EX_TRANSPARENT) != 0) return true;

            found = new WindowTarget(hwnd, bounds, className);
            return false; // 找到最上层窗口，停止枚举
        };

        NativeMethods.EnumWindows(callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return shellHit ? null : found;
    }

    /// <summary>
    /// 枚举当前所有可见顶层窗口的 DWM 扩展边框（全局物理像素，未裁剪），用于选区吸附候选。
    /// 排除：本进程窗口、不可见/最小化/cloaked 窗口、桌面/Shell 窗口、WS_EX_TOOLWINDOW、WS_EX_TRANSPARENT。
    /// 裁剪到当前显示器与去重由 Core 的 SnapTargetSet.Build 完成。
    /// </summary>
    public static List<PixelRect> GetVisibleWindowRects(uint ownProcessId)
    {
        var result = new List<PixelRect>();
        NativeMethods.EnumWindowsProc callback = (IntPtr hwnd, IntPtr lParam) =>
        {
            if (GetProcessId(hwnd) == ownProcessId) return true;
            if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd)) return true;
            if (IsCloaked(hwnd)) return true;
            if (IsShellOrDesktop(hwnd, out _)) return true;

            long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0) return true;
            if ((exStyle & NativeMethods.WS_EX_TRANSPARENT) != 0) return true;

            if (!TryGetFrameBounds(hwnd, out PixelRect bounds)) return true;
            result.Add(bounds);
            return true;
        };

        NativeMethods.EnumWindows(callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        return result;
    }

    private static bool TryGetCandidate(IntPtr hwnd, uint ownProcessId, out WindowTarget target)
    {
        target = default;
        if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd))
        {
            return false;
        }

        if (GetProcessId(hwnd) == ownProcessId || IsCloaked(hwnd))
        {
            return false;
        }

        if (IsShellOrDesktop(hwnd, out _))
        {
            return false;
        }

        if (!TryGetFrameBounds(hwnd, out PixelRect bounds))
        {
            return false;
        }

        target = new WindowTarget(hwnd, bounds, GetClassName(hwnd));
        return true;
    }

    private static bool TryGetFrameBounds(IntPtr hwnd, out PixelRect bounds)
    {
        bounds = default;

        int hr = NativeMethods.DwmGetWindowAttributeRect(
            hwnd,
            NativeMethods.DWMWA_EXTENDED_FRAME_BOUNDS,
            out NativeMethods.RECT dwm,
            Marshal.SizeOf<NativeMethods.RECT>());

        if (hr == 0 && dwm.Right > dwm.Left && dwm.Bottom > dwm.Top)
        {
            bounds = PixelRect.FromLtrb(dwm.Left, dwm.Top, dwm.Right, dwm.Bottom);
            return true;
        }

        if (!NativeMethods.GetWindowRect(hwnd, out NativeMethods.RECT rect))
        {
            return false;
        }

        if (rect.Right <= rect.Left || rect.Bottom <= rect.Top)
        {
            return false;
        }

        bounds = PixelRect.FromLtrb(rect.Left, rect.Top, rect.Right, rect.Bottom);
        return true;
    }

    private static bool IsCloaked(IntPtr hwnd)
    {
        int hr = NativeMethods.DwmGetWindowAttributeInt(hwnd, NativeMethods.DWMWA_CLOAKED, out int cloaked, sizeof(int));
        return hr == 0 && cloaked != 0;
    }

    private static bool IsShellOrDesktop(IntPtr hwnd, out string className)
    {
        className = GetClassName(hwnd);
        return IsShellOrDesktop(hwnd, className);
    }

    private static bool IsShellOrDesktop(IntPtr hwnd, string className)
    {
        if (hwnd == NativeMethods.GetShellWindow() || hwnd == NativeMethods.GetDesktopWindow())
        {
            return true;
        }

        return ShellClasses.Contains(className);
    }

    private static uint GetProcessId(IntPtr hwnd)
    {
        NativeMethods.GetWindowThreadProcessId(hwnd, out uint pid);
        return pid;
    }

    private static string GetClassName(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        int len = NativeMethods.GetClassName(hwnd, sb, sb.Capacity);
        return len > 0 ? sb.ToString(0, len) : string.Empty;
    }
}
