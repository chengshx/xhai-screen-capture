using System.Runtime.InteropServices;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.Core.Branding;

namespace XhaiScreenCapture.App.Tray;

/// <summary>
/// 基于 Shell_NotifyIcon 的托盘图标（v0.7）：左键双击打开设置窗口，右键菜单“截图 / 设置… / 退出”，并支持气泡提示。
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const uint IconId = 1;
    private const uint MenuCommandCapture = 1;
    private const uint MenuCommandExit = 2;
    private const uint MenuCommandSettings = 3;
    private const uint MenuCommandDelayedCapture = 4;
    private const uint MenuCommandHistory = 5;
    private const uint MenuCommandCancelPinClickThrough = 6;
    private const uint MenuCommandGif = 7;
    private const uint MenuCommandCheckUpdate = 8;
    private const int DefaultIconResourceId = 32512; // IDI_APPLICATION

    private readonly IntPtr _hwnd;
    private readonly Action _onCapture;
    private readonly Action _onDelayedCapture;
    private readonly Action _onHistory;
    private readonly Action _onSettings;
    private readonly Action? _onCancelPinClickThrough;
    private readonly Action _onExit;
    private readonly Action? _onGif;
    private readonly Action? _onCheckUpdate;

    private IntPtr _hIcon;
    private bool _ownsIcon;
    private bool _installed;
    private string _tooltip = AppBrand.Name;
    private string? _hotkeyLabel;
    private string? _gifHotkeyLabel;
    private int _delaySeconds;

    public TrayIcon(IntPtr hwnd, Action onCapture, Action onDelayedCapture, Action onHistory, Action onSettings, Action onExit, Action? onCancelPinClickThrough = null, Action? onGif = null, Action? onCheckUpdate = null)
    {
        _hwnd = hwnd;
        _onCapture = onCapture;
        _onDelayedCapture = onDelayedCapture;
        _onHistory = onHistory;
        _onSettings = onSettings;
        _onCancelPinClickThrough = onCancelPinClickThrough;
        _onGif = onGif;
        _onCheckUpdate = onCheckUpdate;
        _onExit = onExit;
    }

    /// <summary>v0.14：更新托盘菜单「延时截图（N 秒）」项；0 时隐藏该菜单项。</summary>
    public void SetDelaySeconds(int seconds)
    {
        _delaySeconds = seconds > 0 ? seconds : 0;
    }

    public bool Install(string tooltip, string? hotkeyLabel)
    {
        _tooltip = tooltip;
        _hotkeyLabel = hotkeyLabel;
        LoadTrayIcon();

        var data = NewData(NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP);
        data.uCallbackMessage = NativeMethods.WM_TRAYICON;
        data.hIcon = _hIcon;
        data.szTip = Truncate(_tooltip, 127);

        _installed = NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_ADD, ref data);
        if (!_installed)
        {
            int error = Marshal.GetLastWin32Error();
            AppLog.Error($"Shell_NotifyIcon(NIM_ADD) 失败 err={error}");
        }
        else
        {
            AppLog.Info("tray-installed");
        }

        return _installed;
    }

    public void SetTooltip(string tooltip)
    {
        _tooltip = tooltip;
        if (!_installed)
        {
            return;
        }

        var data = NewData(NativeMethods.NIF_TIP | NativeMethods.NIF_SHOWTIP);
        data.szTip = Truncate(tooltip, 127);
        NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_MODIFY, ref data);
    }

    public void SetHotkeyLabel(string? hotkeyLabel)
    {
        _hotkeyLabel = hotkeyLabel;
    }

    /// <summary>v0.22：更新托盘菜单「GIF 录屏 (快捷键)」项使用的快捷键文本；null/空表示热键禁用。</summary>
    public void SetGifHotkeyLabel(string? gifHotkeyLabel)
    {
        _gifHotkeyLabel = gifHotkeyLabel;
    }

    public void ShowBalloon(string title, string text, bool warning)
    {
        AppLog.Info($"tray-balloon warning={warning} title={title} text={text.Replace('\n', ' ')}");
        if (!_installed)
        {
            return;
        }

        var data = NewData(NativeMethods.NIF_INFO);
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(text, 255);
        data.dwInfoFlags = warning ? NativeMethods.NIIF_WARNING : NativeMethods.NIIF_INFO;
        data.uTimeoutOrVersion = 10000;

        bool ok = NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_MODIFY, ref data);
        if (!ok)
        {
            int error = Marshal.GetLastWin32Error();
            AppLog.Error($"Shell_NotifyIcon(NIM_MODIFY balloon) 失败 err={error}");
        }
    }

    /// <summary>由消息窗口的 WndProc 调用。</summary>
    public void HandleMessage(int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != NativeMethods.WM_TRAYICON)
        {
            return;
        }

        handled = true;
        int mouseMessage = (int)(lParam.ToInt64() & 0xFFFF);

        switch (mouseMessage)
        {
            case NativeMethods.WM_RBUTTONUP:
            case NativeMethods.WM_CONTEXTMENU:
                ShowContextMenu();
                break;
            case NativeMethods.WM_LBUTTONDBLCLK:
                AppLog.Info("tray-double-click action=settings");
                _onSettings();
                break;
        }
    }

    private void ShowContextMenu()
    {
        IntPtr menu = NativeMethods.CreatePopupMenu();
        if (menu == IntPtr.Zero)
        {
            return;
        }

        try
        {
            string captureLabel = string.IsNullOrEmpty(_hotkeyLabel) ? Loc.T("截图") : Loc.F($"截图 ({_hotkeyLabel})");
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandCapture), captureLabel);
            if (_delaySeconds > 0)
            {
                // v0.14：设置延时截图后提供独立菜单项；无延时（0）时不显示。
                NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandDelayedCapture), Loc.F($"延时截图（{_delaySeconds} 秒）"));
            }

            string gifLabel = string.IsNullOrEmpty(_gifHotkeyLabel) ? Loc.T("GIF 录屏") : Loc.F($"GIF 录屏 ({_gifHotkeyLabel})");
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandGif), gifLabel);

            NativeMethods.AppendMenu(menu, NativeMethods.MF_SEPARATOR, UIntPtr.Zero, null);
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandHistory), Loc.T("截图历史…"));
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandSettings), Loc.T("设置…"));
            // v0.23：手动检查在线更新（独立于自动检查开关）。
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandCheckUpdate), Loc.T("检查更新…"));
            // v0.17：贴图鼠标穿透后唯一恢复入口（穿透状态不持久化）。
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandCancelPinClickThrough), Loc.T("取消贴图鼠标穿透"));
            NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, new UIntPtr(MenuCommandExit), Loc.T("退出"));

            NativeMethods.GetCursorPos(out NativeMethods.POINT pt);
            NativeMethods.SetForegroundWindow(_hwnd);

            int command = NativeMethods.TrackPopupMenuEx(
                menu,
                NativeMethods.TPM_RETURNCMD | NativeMethods.TPM_NONOTIFY | NativeMethods.TPM_RIGHTBUTTON,
                pt.X,
                pt.Y,
                _hwnd,
                IntPtr.Zero);

            // 托盘菜单规范：TrackPopupMenu 返回后向窗口投递 WM_NULL，避免菜单残留。
            NativeMethods.PostMessage(_hwnd, NativeMethods.WM_NULL, IntPtr.Zero, IntPtr.Zero);

            if (command == (int)MenuCommandCapture)
            {
                AppLog.Info("tray-menu capture");
                _onCapture();
            }
            else if (command == (int)MenuCommandDelayedCapture)
            {
                AppLog.Info($"tray-menu delayed-capture delay={_delaySeconds}");
                _onDelayedCapture();
            }
            else if (command == (int)MenuCommandHistory)
            {
                AppLog.Info("tray-menu history");
                _onHistory();
            }
            else if (command == (int)MenuCommandGif)
            {
                AppLog.Info("tray-menu gif");
                _onGif?.Invoke();
            }
            else if (command == (int)MenuCommandSettings)
            {
                AppLog.Info("tray-menu settings");
                _onSettings();
            }
            else if (command == (int)MenuCommandCheckUpdate)
            {
                AppLog.Info("tray-menu check-update");
                _onCheckUpdate?.Invoke();
            }
            else if (command == (int)MenuCommandCancelPinClickThrough)
            {
                AppLog.Info("tray-menu cancel-pin-clickthrough");
                _onCancelPinClickThrough?.Invoke();
            }
            else if (command == (int)MenuCommandExit)
            {
                AppLog.Info("tray-menu exit");
                _onExit();
            }
        }
        finally
        {
            NativeMethods.DestroyMenu(menu);
        }
    }

    private void LoadTrayIcon()
    {
        _hIcon = IntPtr.Zero;
        _ownsIcon = false;

        try
        {
            string? exePath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exePath))
            {
                uint extracted = NativeMethods.ExtractIconEx(exePath, 0, out IntPtr large, out IntPtr small, 1);
                if (large != IntPtr.Zero)
                {
                    NativeMethods.DestroyIcon(large);
                }

                if (extracted > 0 && small != IntPtr.Zero)
                {
                    _hIcon = small;
                    _ownsIcon = true;
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("提取程序图标失败，使用系统默认图标", ex);
        }

        _hIcon = NativeMethods.LoadIcon(IntPtr.Zero, new IntPtr(DefaultIconResourceId));
    }

    public void Dispose()
    {
        if (_installed)
        {
            var data = NewData(0);
            NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_DELETE, ref data);
            _installed = false;
        }

        if (_ownsIcon && _hIcon != IntPtr.Zero)
        {
            NativeMethods.DestroyIcon(_hIcon);
        }

        _hIcon = IntPtr.Zero;
        _ownsIcon = false;
    }

    private NativeMethods.NOTIFYICONDATAW NewData(uint flags) => new()
    {
        cbSize = Marshal.SizeOf<NativeMethods.NOTIFYICONDATAW>(),
        hWnd = _hwnd,
        uID = IconId,
        uFlags = flags,
        uCallbackMessage = 0,
        hIcon = IntPtr.Zero,
        szTip = string.Empty,
        szInfo = string.Empty,
        szInfoTitle = string.Empty,
        guidItem = Guid.Empty,
        hBalloonIcon = IntPtr.Zero,
    };

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
