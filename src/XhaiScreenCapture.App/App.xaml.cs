using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.App.Tray;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Input;

namespace XhaiScreenCapture;

/// <summary>
/// 应用入口：单实例 Mutex、消息窗口、托盘、全局热键、截图会话生命周期。
/// 无主窗口，ShutdownMode=OnExplicitShutdown，由托盘“退出”结束进程。
/// </summary>
public partial class XhaiApp : System.Windows.Application
{
    private const int HotkeyId = 0x5848; // 'XH'
    private const string InstanceMutexName = @"Local\XhaiScreenCapture.SingleInstance";

    private Mutex? _instanceMutex;
    private bool _ownsMutex;
    private HwndSource? _messageSource;
    private TrayIcon? _tray;
    private CaptureSession? _session;
    private bool _hotkeyRegistered;
    private HotkeyGesture _hotkey = HotkeyGesture.Default;
    private int _lastHotkeyError;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppLog.Initialize();
        DispatcherUnhandledException += (_, args) => AppLog.Error("dispatcher-unhandled", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => AppLog.Error("appdomain-unhandled", args.ExceptionObject as Exception);

        _instanceMutex = new Mutex(initiallyOwned: true, InstanceMutexName, out bool createdNew);
        _ownsMutex = createdNew;
        if (!createdNew)
        {
            AppLog.Info("instance=second exit");
            System.Windows.MessageBox.Show(
                "xhai 截图已在运行。\n\n按热键开始截图，或右键任务栏托盘图标选择“截图 / 退出”。",
                "xhai 截图",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown(0);
            return;
        }

        try
        {
            InitializeTrayAndHotkey(e.Args);
        }
        catch (Exception ex)
        {
            AppLog.Error("startup failed", ex);
            System.Windows.MessageBox.Show("xhai 截图启动失败：\n" + ex.Message, "xhai 截图", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void InitializeTrayAndHotkey(IReadOnlyList<string> args)
    {
        // 隐藏的 message-only 窗口：接收 WM_HOTKEY 与托盘回调消息。
        var parameters = new HwndSourceParameters("XhaiScreenCaptureMessageWindow")
        {
            ParentWindow = NativeMethods.HWND_MESSAGE,
            WindowStyle = 0,
            Width = 0,
            Height = 0,
        };
        _messageSource = new HwndSource(parameters);
        _messageSource.AddHook(WndProc);

        try
        {
            IntPtr threadContext = NativeMethods.GetThreadDpiAwarenessContext();
            bool perMonitorV2 = NativeMethods.AreDpiAwarenessContextsEqual(threadContext, new IntPtr(-4));
            int awareness = NativeMethods.GetAwarenessFromDpiAwarenessContext(threadContext);
            AppLog.Info($"dpi-awareness awareness={awareness} perMonitorV2={perMonitorV2}");
        }
        catch (Exception ex)
        {
            AppLog.Error("读取 DPI 感知级别失败", ex);
        }

        (HotkeyGesture gesture, string? configWarning) = ResolveHotkey(args);
        _hotkey = gesture;
        AppLog.Info($"hotkey configured={gesture.ToDisplayString()} mods=0x{gesture.ToWin32Modifiers():X} vk=0x{gesture.VirtualKey:X2}");

        _tray = new TrayIcon(
            _messageSource.Handle,
            onCapture: () => Dispatcher.BeginInvoke(new Action(() => TriggerCapture("tray", startTimestamp: null)), DispatcherPriority.Input),
            onExit: () => Dispatcher.BeginInvoke(new Action(ExitApplication)));

        _tray.Install($"xhai 截图 — {gesture.ToDisplayString()} 截图，右键菜单", gesture.ToDisplayString());

        string? warning = configWarning;
        if (TryRegisterHotkey(gesture))
        {
            _tray.SetTooltip($"xhai 截图 — {_hotkey.ToDisplayString()} 截图，右键菜单");
            _tray.SetHotkeyLabel(_hotkey.ToDisplayString());
        }
        else
        {
            int firstError = _lastHotkeyError;
            string attempted = gesture.ToDisplayString();

            if (gesture != HotkeyGesture.Default && TryRegisterHotkey(HotkeyGesture.Default))
            {
                _hotkey = HotkeyGesture.Default;
                _tray.SetTooltip($"xhai 截图 — {_hotkey.ToDisplayString()} 截图，右键菜单");
                _tray.SetHotkeyLabel(_hotkey.ToDisplayString());
                warning = $"自定义热键 {attempted} 注册失败（{DescribeHotkeyError(firstError)}），已回退为默认热键 {_hotkey.ToDisplayString()}。";
            }
            else
            {
                _hotkey = gesture;
                _tray.SetTooltip("xhai 截图 — 全局热键不可用，请用托盘菜单截图");
                _tray.SetHotkeyLabel(null);
                warning = $"热键 {attempted} 注册失败（{DescribeHotkeyError(firstError)}），可能已被其他程序占用。\n请使用托盘菜单“截图”，或通过 --hotkey / settings.json 更换热键。";
            }
        }

        if (!string.IsNullOrEmpty(warning))
        {
            AppLog.Info($"startup-warning: {warning.Replace('\n', ' ')}");
            _tray.ShowBalloon("xhai 截图", warning, warning: true);
        }

        // 空闲时在屏幕外预热一次，消除首次热键的 JIT / 模板 / 字体冷启动开销。
        Warmup.Schedule(Dispatcher);
    }

    private bool TryRegisterHotkey(HotkeyGesture gesture)
    {
        if (_messageSource is null)
        {
            return false;
        }

        if (_hotkeyRegistered)
        {
            NativeMethods.UnregisterHotKey(_messageSource.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }

        Marshal.SetLastPInvokeError(0);
        bool ok = NativeMethods.RegisterHotKey(_messageSource.Handle, HotkeyId, gesture.ToWin32Modifiers(), (uint)gesture.VirtualKey);
        _lastHotkeyError = ok ? 0 : Marshal.GetLastWin32Error();
        _hotkeyRegistered = ok;
        AppLog.Info($"hotkey register gesture={gesture.ToDisplayString()} ok={ok} err={_lastHotkeyError}");
        return ok;
    }

    private static string DescribeHotkeyError(int error) => error == 1409
        ? "错误 1409：热键已被占用"
        : $"Win32 错误 {error}";

    private static (HotkeyGesture Gesture, string? Warning) ResolveHotkey(IReadOnlyList<string> args)
    {
        string? cliValue = null;
        for (int i = 0; i < args.Count; i++)
        {
            string arg = args[i];
            if (arg.Equals("--hotkey", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Count)
            {
                cliValue = args[++i];
            }
            else if (arg.StartsWith("--hotkey=", StringComparison.OrdinalIgnoreCase))
            {
                cliValue = arg["--hotkey=".Length..];
            }
        }

        if (!string.IsNullOrWhiteSpace(cliValue))
        {
            if (HotkeyGesture.TryParse(cliValue, out HotkeyGesture parsed, out string error))
            {
                AppLog.Info($"hotkey source=cli value={cliValue}");
                return (parsed, null);
            }

            return (HotkeyGesture.Default, $"命令行 --hotkey 无效：{error} 已使用默认热键 {HotkeyGesture.Default.ToDisplayString()}。");
        }

        string settingsPath = GetSettingsPath();
        if (File.Exists(settingsPath))
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(settingsPath));
                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("hotkey", out JsonElement property) &&
                    property.ValueKind == JsonValueKind.String)
                {
                    string? raw = property.GetString();
                    if (HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out string error))
                    {
                        AppLog.Info($"hotkey source=settings path=\"{settingsPath}\" value={raw}");
                        return (parsed, null);
                    }

                    return (HotkeyGesture.Default, $"settings.json 中的 hotkey 无效：{error} 已使用默认热键 {HotkeyGesture.Default.ToDisplayString()}。");
                }
            }
            catch (Exception ex)
            {
                AppLog.Error($"读取 settings.json 失败 path=\"{settingsPath}\"", ex);
                return (HotkeyGesture.Default, $"settings.json 读取失败，已使用默认热键 {HotkeyGesture.Default.ToDisplayString()}。");
            }
        }

        return (HotkeyGesture.Default, null);
    }

    private static string GetSettingsPath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XhaiScreenCapture", "settings.json");

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            long timestamp = Stopwatch.GetTimestamp();
            AppLog.Info("event=hotkey");
            // 先让消息钩子返回，再在 UI 线程立即开始捕获与展示，尽量压低延迟。
            Dispatcher.BeginInvoke(new Action(() => TriggerCapture("hotkey", timestamp)), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_TRAYICON)
        {
            _tray?.HandleMessage(msg, wParam, lParam, ref handled);
        }

        return IntPtr.Zero;
    }

    private void TriggerCapture(string trigger, long? startTimestamp)
    {
        if (_exiting)
        {
            return;
        }

        if (_session is not null)
        {
            AppLog.Info($"event=capture-ignored trigger={trigger} reason=session-active");
            return;
        }

        long start = startTimestamp ?? Stopwatch.GetTimestamp();
        CaptureSession? session = null;

        try
        {
            AppLog.Info($"event=capture-start trigger={trigger}");
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            MonitorEnumerator.LogMonitors(monitors);
            var layout = new MonitorLayout(monitors);
            List<FrozenFrame> frames = ScreenCapturer.CaptureAll(monitors);
            if (frames.Any(f => !f.Captured))
            {
                AppLog.Error("部分显示器截屏失败，已使用黑色占位。");
            }

            AppLog.Info($"latency captured_ms={ElapsedMs(start):0.0}");

            session = new CaptureSession(
                layout,
                frames,
                start,
                OnSessionCompleted,
                OnSessionCanceled,
                message => _tray?.ShowBalloon("xhai 截图", message, warning: true));

            _session = session;
            session.Show();
            AppLog.Info($"latency shown_ms={ElapsedMs(start):0.0} windows={layout.Count}");
        }
        catch (Exception ex)
        {
            AppLog.Error("capture failed", ex);
            if (session is not null)
            {
                try
                {
                    session.Cancel();
                }
                catch (Exception cancelException)
                {
                    AppLog.Error("cleanup failed after capture error", cancelException);
                }
            }

            if (ReferenceEquals(_session, session))
            {
                _session = null;
            }

            _tray?.ShowBalloon("截图失败", "无法启动截图：" + ex.Message, warning: true);
        }
    }

    private void OnSessionCompleted(CaptureSession session, SessionResult result)
    {
        if (ReferenceEquals(_session, session))
        {
            _session = null;
        }

        try
        {
            if (result.SavePath is null)
            {
                ClipboardWriter.Copy(result.Image);
                AppLog.Info($"event=copied width={result.Image.PixelWidth} height={result.Image.PixelHeight} px");
            }
            else
            {
                PngWriter.Save(result.Image, result.SavePath);
                AppLog.Info($"event=saved path=\"{result.SavePath}\" width={result.Image.PixelWidth} height={result.Image.PixelHeight} px");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("output failed", ex);
            _tray?.ShowBalloon(result.SavePath is null ? "复制失败" : "保存失败", ex.Message, warning: true);
        }
    }

    private void OnSessionCanceled(CaptureSession session)
    {
        if (ReferenceEquals(_session, session))
        {
            _session = null;
        }

        AppLog.Info("event=session-closed");
    }

    private void ExitApplication()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        AppLog.Info("event=exit-requested");
        try
        {
            _session?.Cancel();
        }
        catch (Exception ex)
        {
            AppLog.Error("cancel before exit failed", ex);
        }

        _session = null;
        Shutdown(0);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _exiting = true;

        if (_session is not null)
        {
            try
            {
                _session.Cancel();
            }
            catch (Exception ex)
            {
                AppLog.Error("cancel in OnExit failed", ex);
            }

            _session = null;
        }

        if (_hotkeyRegistered && _messageSource is not null)
        {
            NativeMethods.UnregisterHotKey(_messageSource.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }

        _tray?.Dispose();
        _tray = null;

        if (_messageSource is not null)
        {
            _messageSource.RemoveHook(WndProc);
            _messageSource.Dispose();
            _messageSource = null;
        }

        if (_instanceMutex is not null)
        {
            if (_ownsMutex)
            {
                try
                {
                    _instanceMutex.ReleaseMutex();
                }
                catch (Exception ex)
                {
                    AppLog.Error("mutex release failed", ex);
                }
            }

            _instanceMutex.Dispose();
            _instanceMutex = null;
            _ownsMutex = false;
        }

        AppLog.Info("app-exit");
        base.OnExit(e);
    }

    private static double ElapsedMs(long startTimestamp) =>
        (Stopwatch.GetTimestamp() - startTimestamp) * 1000.0 / Stopwatch.Frequency;
}
