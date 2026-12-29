using System.Runtime.InteropServices;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Input;

namespace XhaiScreenCapture.App.Hotkey;

internal readonly record struct HotkeyProbeResult(bool Available, int Error)
{
    /// <summary>Win32 ERROR_HOTKEY_ALREADY_REGISTERED。</summary>
    public bool Occupied => !Available && Error == 1409;
}

/// <summary>
/// 热键占用实时探测：临时 RegisterHotKey（线程队列，不创建窗口）后立即注销。
/// 仅用于设置页输入/录制时的即时反馈；真正保存时仍由 App.ApplySettingsCore 注册并处理失败回滚。
/// </summary>
internal static class HotkeyProbe
{
    private const int ProbeHotkeyId = 0x584A; // 'XH' + 2，与主热键 id 0x5848 区分

    public static HotkeyProbeResult Probe(HotkeyGesture gesture)
    {
        // 清理可能的残留（例如上次异常中断）。
        NativeMethods.UnregisterHotKey(IntPtr.Zero, ProbeHotkeyId);
        Marshal.SetLastPInvokeError(0);
        bool ok = NativeMethods.RegisterHotKey(IntPtr.Zero, ProbeHotkeyId, gesture.ToWin32Modifiers(), (uint)gesture.VirtualKey);
        int error = ok ? 0 : Marshal.GetLastWin32Error();
        if (ok)
        {
            NativeMethods.UnregisterHotKey(IntPtr.Zero, ProbeHotkeyId);
        }

        return new HotkeyProbeResult(ok, error);
    }

    public static string DescribeError(int error) => error == 1409
        ? Loc.T("错误 1409：热键已被占用")
        : Loc.F($"Win32 错误 {error}");
}
