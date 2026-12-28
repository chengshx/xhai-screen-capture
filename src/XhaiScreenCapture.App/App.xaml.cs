using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using XhaiScreenCapture.App.Autostart;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.App.Pinning;
using XhaiScreenCapture.App.Settings;
using XhaiScreenCapture.App.Tray;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Autostart;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture;

/// <summary>
/// 应用入口：单实例 Mutex、消息窗口、托盘、全局热键、设置、截图会话生命周期。
/// 无主窗口，ShutdownMode=OnExplicitShutdown，由托盘“退出”结束进程。
/// 带 --autostart 启动（开机自启）时静默常驻托盘：不弹设置、不弹气泡/提示框（警告只写日志）。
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
    private PinManager? _pinManager;
    private SettingsWindow? _settingsWindow;
    private SettingsStore? _settingsStore;
    private SettingsApplyResult? _lastSettingsApplyResult;
    private AppSettings _settings = AppSettings.Default;
    private bool _hotkeyRegistered;
    private HotkeyGesture _hotkey = HotkeyGesture.Default;
    private int _lastHotkeyError;
    private bool _silentStartup;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppLog.Initialize();
        DispatcherUnhandledException += (_, args) => AppLog.Error("dispatcher-unhandled", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => AppLog.Error("appdomain-unhandled", args.ExceptionObject as Exception);
        UiFontService.EnsureDefault();

        _silentStartup = AutostartCommand.HasAutostartArgument(e.Args);
        AppLog.Info($"startup silent={_silentStartup} args={e.Args.Length}");

        _instanceMutex = new Mutex(initiallyOwned: true, InstanceMutexName, out bool createdNew);
        _ownsMutex = createdNew;
        if (!createdNew)
        {
            // 开机自启触发的第二实例静默退出，不打扰已运行的实例。
            AppLog.Info($"instance=second exit silent={_silentStartup}");
            if (!_silentStartup)
            {
                AppDialog.Show(
                    $"{AppBrand.Name}已在运行。\n\n按热键开始截图，或双击任务栏托盘图标打开设置，右键托盘图标选择“截图 / 设置… / 退出”。",
                    AppBrand.Name,
                    AppDialogKind.Info);
            }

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
            if (!_silentStartup)
            {
                AppDialog.Show($"{AppBrand.Name}启动失败：\n" + ex.Message, AppBrand.Name, AppDialogKind.Error);
            }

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

        // 设置读取集中在 SettingsStore/SettingsCodec：缺失/损坏回退默认并记录日志。
        _settingsStore = new SettingsStore(GetSettingsPath());
        SettingsLoadResult settingsLoad = _settingsStore.Load();
        _settings = settingsLoad.Settings;
        AppLog.Info($"settings loaded path=\"{_settingsStore.FilePath}\" existed={settingsLoad.FileExisted} usedDefaults={settingsLoad.UsedDefaults} warnings={settingsLoad.Warnings.Count}");
        string? warning = settingsLoad.WarningText;
        if (!string.IsNullOrEmpty(warning))
        {
            AppLog.Info($"startup-warning: {warning.Replace('\n', ' ')}");
        }

        UiFontService.Apply(_settings.UiFont);
        AppLog.Info($"autostart registry-enabled={AutostartManager.IsEnabled()} settings-autostart={_settings.Autostart} host-framework-dependent={AutostartManager.IsFrameworkDependentHost()}");
        _pinManager = new PinManager(() => _settings.SaveDirectory, () => _settings.FileNameTemplate);

        (HotkeyGesture gesture, string? cliWarning, string hotkeySource) = ResolveHotkey(args, _settings.Hotkey);
        warning = CombineWarnings(warning, cliWarning);
        _hotkey = gesture;
        AppLog.Info($"hotkey configured={gesture.ToDisplayString()} mods=0x{gesture.ToWin32Modifiers():X} vk=0x{gesture.VirtualKey:X2} source={hotkeySource}");

        _tray = new TrayIcon(
            _messageSource.Handle,
            onCapture: () => Dispatcher.BeginInvoke(new Action(() => TriggerCapture("tray", startTimestamp: null)), DispatcherPriority.Input),
            onSettings: () => Dispatcher.BeginInvoke(new Action(OpenSettingsWindow)),
            onExit: () => Dispatcher.BeginInvoke(new Action(ExitApplication)));

        _tray.Install(AppBrand.TrayTooltip(gesture.ToDisplayString()), gesture.ToDisplayString());

        if (TryRegisterHotkey(gesture))
        {
            UpdateTrayHotkeyUi();
        }
        else
        {
            int firstError = _lastHotkeyError;
            string attempted = gesture.ToDisplayString();

            if (gesture != HotkeyGesture.Default && TryRegisterHotkey(HotkeyGesture.Default))
            {
                _hotkey = HotkeyGesture.Default;
                UpdateTrayHotkeyUi();
                warning = CombineWarnings(warning, $"自定义热键 {attempted} 注册失败（{DescribeHotkeyError(firstError)}），已回退为默认热键 {_hotkey.ToDisplayString()}。");
            }
            else
            {
                _hotkey = gesture;
                UpdateTrayHotkeyUi();
                warning = CombineWarnings(warning, $"热键 {attempted} 注册失败（{DescribeHotkeyError(firstError)}），可能已被其他程序占用。\n请使用托盘菜单“截图”，或在托盘菜单“设置…”中更换热键。");
            }
        }

        if (!string.IsNullOrEmpty(warning))
        {
            AppLog.Info($"startup-warning: {warning.Replace('\n', ' ')}");
            if (!_silentStartup)
            {
                _tray.ShowBalloon(AppBrand.Name, warning, warning: true);
            }
        }

        // 空闲时在屏幕外预热一次，消除首次热键的 JIT / 模板 / 字体冷启动开销。
        Warmup.Schedule(Dispatcher);
    }

    private void UpdateTrayHotkeyUi()
    {
        if (_tray is null)
        {
            return;
        }

        if (_hotkeyRegistered)
        {
            _tray.SetTooltip(AppBrand.TrayTooltip(_hotkey.ToDisplayString()));
            _tray.SetHotkeyLabel(_hotkey.ToDisplayString());
        }
        else
        {
            _tray.SetTooltip(AppBrand.TrayTooltipUnavailable);
            _tray.SetHotkeyLabel(null);
        }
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

    private static string? CombineWarnings(string? first, string? second)
    {
        if (string.IsNullOrEmpty(first)) return string.IsNullOrEmpty(second) ? null : second;
        if (string.IsNullOrEmpty(second)) return first;
        return first + "\n" + second;
    }

    private static (HotkeyGesture Gesture, string? Warning, string Source) ResolveHotkey(IReadOnlyList<string> args, string settingsHotkey)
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

        HotkeyGesture settingsGesture = HotkeyGesture.TryParse(settingsHotkey, out HotkeyGesture parsedSettings, out _)
            ? parsedSettings
            : HotkeyGesture.Default;

        if (!string.IsNullOrWhiteSpace(cliValue))
        {
            if (HotkeyGesture.TryParse(cliValue, out HotkeyGesture parsed, out string error))
            {
                AppLog.Info($"hotkey source=cli value={cliValue}");
                return (parsed, null, "cli");
            }

            string warning = $"命令行 --hotkey 无效：{error} 已使用设置热键 {settingsGesture.ToDisplayString()}。";
            return (settingsGesture, warning, "settings-fallback");
        }

        return settingsHotkey == AppSettings.DefaultHotkey
            ? (settingsGesture, null, "default/settings")
            : (settingsGesture, null, "settings");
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
        else if (msg == NativeMethods.WM_DISPLAYCHANGE)
        {
            // 消息窗口通常收不到广播；覆盖窗口各自在 OverlayWndProc 中处理。这里兜底记录并取消会话。
            AppLog.Info("event=display-change window=message");
            _session?.NotifyDisplayChanged("message-window");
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

            CaptureOptions options = CaptureOptions.FromSettings(_settings);
            session = new CaptureSession(
                layout,
                frames,
                options,
                start,
                OnSessionCompleted,
                OnSessionCanceled,
                message => _tray?.ShowBalloon(AppBrand.Name, message, warning: true));

            _session = session;
            session.Show();
            AppLog.Info($"latency shown_ms={ElapsedMs(start):0.0} windows={layout.Count} options(magnifier={options.MagnifierEnabled},snap={options.SnapEnabled},threshold={options.SnapThresholdPx},saveDir={(options.SaveDirectory is null ? "<default>" : options.SaveDirectory)},toolbarLabels={options.ToolbarLabels},uiFont=\"{UiFontService.Current.EffectiveSource}\" fallback={UiFontService.Current.IsFallback})");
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

    // ------------------------------------------------------------------ 设置窗口与立即应用

    private void OpenSettingsWindow()
    {
        if (_exiting)
        {
            return;
        }

        if (_session is not null)
        {
            // 覆盖层打开期间不新开设置窗口（正常操作下托盘被覆盖层遮挡，这里只是兜底）。
            AppLog.Info("settings-window ignored reason=session-active");
            return;
        }

        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }

            _settingsWindow.Activate();
            return;
        }

        // 显示当前生效热键（可能是 --hotkey 覆盖或启动回退后的结果）；开机自启以注册表真实值为准。
        AppSettings current = _settings with { Hotkey = _hotkey.ToDisplayString() };
        bool autostartActual = AutostartManager.IsEnabled();
        var window = new SettingsWindow(current, autostartActual, _hotkeyRegistered, ApplySettingsFromWindow);
        _settingsWindow = window;
        _lastSettingsApplyResult = null;
        AppLog.Info($"settings-window open hotkey={current.Hotkey} registered={_hotkeyRegistered} autostartRegistry={autostartActual}");

        try
        {
            bool? saved = window.ShowDialog();
            AppLog.Info($"settings-window closed saved={saved == true}");

            if (saved == true)
            {
                SettingsApplyResult? result = _lastSettingsApplyResult;
                if (!string.IsNullOrEmpty(result?.Warning))
                {
                    _tray?.ShowBalloon("设置已保存", result!.Warning!, warning: true);
                }
                else
                {
                    _tray?.ShowBalloon(AppBrand.Name, "设置已保存并立即生效。", warning: false);
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("settings window failed", ex);
            _tray?.ShowBalloon("设置", "打开设置窗口失败：" + ex.Message, warning: true);
        }
        finally
        {
            _settingsWindow = null;
        }
    }

    /// <summary>
    /// 设置页点击“保存”后的原子应用：校验 → 重新注册热键（占用/无效时回滚并保留原热键）→
    /// 同步开机自启注册表 → 写入 settings.json；任一步失败都尽量回滚已改动的运行时状态。
    /// </summary>
    private SettingsApplyResult ApplySettingsFromWindow(AppSettings requested, bool autostartDesired)
    {
        SettingsApplyResult result = ApplySettingsCore(requested, autostartDesired);
        _lastSettingsApplyResult = result;
        return result;
    }

    private SettingsApplyResult ApplySettingsCore(AppSettings requested, bool autostartDesired)
    {
        if (_settingsStore is null || _messageSource is null)
        {
            return SettingsApplyResult.Fail("应用尚未完成初始化，无法保存设置。");
        }

        if (!HotkeyGesture.TryParse(requested.Hotkey, out HotkeyGesture newGesture, out string hotkeyError))
        {
            return SettingsApplyResult.Fail($"热键无效：{hotkeyError} 未保存任何更改，原热键保持不变。");
        }

        if (requested.SnapThresholdPx < AppSettings.MinSnapThresholdPx || requested.SnapThresholdPx > AppSettings.MaxSnapThresholdPx)
        {
            return SettingsApplyResult.Fail($"吸附阈值需为 {AppSettings.MinSnapThresholdPx}–{AppSettings.MaxSnapThresholdPx} 的整数（物理像素）。");
        }

        if (!CaptureNaming.TryNormalizeFileNameTemplate(requested.FileNameTemplate, out string normalizedFileNameTemplate, out string? fileNameTemplateError))
        {
            return SettingsApplyResult.Fail($"文件名模板无效：{fileNameTemplateError} 未保存任何更改（可点击“恢复默认”）。");
        }

        string? newDirectory = string.IsNullOrWhiteSpace(requested.SaveDirectory) ? null : requested.SaveDirectory.Trim();
        if (newDirectory is not null)
        {
            try
            {
                newDirectory = Path.GetFullPath(newDirectory);
                Directory.CreateDirectory(newDirectory);
            }
            catch (Exception ex)
            {
                return SettingsApplyResult.Fail($"保存目录不可用：{ex.Message} 未保存任何更改。");
            }
        }

        HotkeyGesture oldGesture = _hotkey;
        bool oldRegistered = _hotkeyRegistered;
        bool hotkeyChanged = false;
        string? warning = null;

        try
        {
            // 1) 热键：新热键与当前不同 → 先注销旧热键再注册新热键；失败回滚并保留原热键。
            if (newGesture != oldGesture)
            {
                if (oldRegistered)
                {
                    NativeMethods.UnregisterHotKey(_messageSource.Handle, HotkeyId);
                    _hotkeyRegistered = false;
                }

                if (!TryRegisterHotkey(newGesture))
                {
                    int error = _lastHotkeyError;
                    bool rolledBack = false;
                    if (oldRegistered)
                    {
                        rolledBack = TryRegisterHotkey(oldGesture);
                    }

                    _hotkeyRegistered = oldRegistered && rolledBack;
                    _hotkey = oldGesture;
                    UpdateTrayHotkeyUi();
                    string suffix = oldRegistered && !rolledBack ? "（原热键重新注册失败，请重试或使用托盘菜单）" : string.Empty;
                    AppLog.Info($"settings apply failed reason=hotkey-occupied attempted={newGesture.ToDisplayString()} old={oldGesture.ToDisplayString()} err={error} rolledBack={rolledBack}");
                    return SettingsApplyResult.Fail($"热键 {newGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(error)}）。已保留原热键 {oldGesture.ToDisplayString()}{suffix}，未保存任何更改。");
                }

                _hotkey = newGesture;
                hotkeyChanged = true;
            }
            else if (!oldRegistered)
            {
                // 热键未变但当前未注册（例如之前被占用）：借保存设置重试一次；仍失败不阻塞其它设置保存，但提示警告。
                if (TryRegisterHotkey(newGesture))
                {
                    hotkeyChanged = true;
                }
                else
                {
                    _hotkeyRegistered = false;
                    warning = $"设置已保存，但热键 {newGesture.ToDisplayString()} 仍未注册（{DescribeHotkeyError(_lastHotkeyError)}），请使用托盘菜单或更换热键。";
                }
            }

            // 2) 开机自启：按设置页目标同步注册表真实值。
            bool oldAutostart = AutostartManager.IsEnabled();
            bool autostartChanged = false;
            if (autostartDesired != oldAutostart)
            {
                try
                {
                    AutostartManager.SetEnabled(autostartDesired);
                    autostartChanged = true;
                }
                catch (Exception ex)
                {
                    AppLog.Error("apply autostart failed", ex);
                    RollbackHotkey(oldGesture, oldRegistered, hotkeyChanged);
                    return SettingsApplyResult.Fail("设置开机自启失败：" + ex.Message + " 未保存任何更改。");
                }
            }

            // 3) 写入 settings.json（同目录临时文件 + 覆盖移动）。
            var final = requested with
            {
                Hotkey = _hotkey.ToDisplayString(),
                SaveDirectory = newDirectory,
                Autostart = autostartDesired,
                SnapThresholdPx = requested.SnapThresholdPx,
                FileNameTemplate = normalizedFileNameTemplate,
            };

            try
            {
                _settingsStore.Save(final);
            }
            catch (Exception ex)
            {
                AppLog.Error("save settings.json failed", ex);
                RollbackHotkey(oldGesture, oldRegistered, hotkeyChanged);
                if (autostartChanged)
                {
                    try
                    {
                        AutostartManager.SetEnabled(oldAutostart);
                    }
                    catch (Exception rollbackException)
                    {
                        AppLog.Error("rollback autostart failed", rollbackException);
                    }
                }

                return SettingsApplyResult.Fail("写入 settings.json 失败：" + ex.Message + " 未保存任何更改。");
            }

            _settings = final;
            try
            {
                UiFontService.Apply(final.UiFont);
            }
            catch (Exception fontEx)
            {
                AppLog.Error("apply ui font failed", fontEx);
            }

            UpdateTrayHotkeyUi();
            AppLog.Info($"settings applied hotkey={_hotkey.ToDisplayString()} registered={_hotkeyRegistered} saveDirectory={(newDirectory is null ? "<default>" : newDirectory)} autostart={autostartDesired} magnifier={final.Magnifier} snap={final.Snap} threshold={final.SnapThresholdPx} toolbarLabels={final.ToolbarLabels} uiFont=\"{final.UiFont}\" fileNameTemplate=\"{final.FileNameTemplate}\" warning={(warning is null ? "none" : warning)}");
            return SettingsApplyResult.Ok("设置已保存", warning);
        }
        catch (Exception ex)
        {
            AppLog.Error("apply settings failed", ex);
            RollbackHotkey(oldGesture, oldRegistered, hotkeyChanged);
            UpdateTrayHotkeyUi();
            return SettingsApplyResult.Fail("保存设置失败：" + ex.Message + " 未保存任何更改。");
        }
    }

    private void RollbackHotkey(HotkeyGesture oldGesture, bool oldRegistered, bool hotkeyChanged)
    {
        if (!hotkeyChanged || _messageSource is null)
        {
            _hotkey = oldGesture;
            UpdateTrayHotkeyUi();
            return;
        }

        if (_hotkeyRegistered)
        {
            NativeMethods.UnregisterHotKey(_messageSource.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }

        _hotkey = oldGesture;
        // 仅当旧热键原本已注册时恢复注册。
        if (oldRegistered)
        {
            TryRegisterHotkey(oldGesture);
        }

        UpdateTrayHotkeyUi();
    }

    // ------------------------------------------------------------------ 会话回调 / 退出

    private void OnSessionCompleted(CaptureSession session, SessionResult result)
    {
        if (ReferenceEquals(_session, session))
        {
            _session = null;
        }

        try
        {
            if (result.Kind == SessionOutputKind.Pin)
            {
                _pinManager ??= new PinManager(() => _settings.SaveDirectory, () => _settings.FileNameTemplate);
                PixelRect origin = result.OriginRect;
                _pinManager.ShowPin(result.Image, origin);
                AppLog.Info($"event=pinned width={result.Image.PixelWidth} height={result.Image.PixelHeight} bounds=({origin.X},{origin.Y},{origin.Width},{origin.Height}) px");
            }
            else if (result.SavePath is null)
            {
                ClipboardWriter.Copy(result.Image);
                AppLog.Info($"event=copied kind={result.Kind} width={result.Image.PixelWidth} height={result.Image.PixelHeight} px");
            }
            else
            {
                PngWriter.Save(result.Image, result.SavePath);
                AppLog.Info($"event=saved kind={result.Kind} path=\"{result.SavePath}\" width={result.Image.PixelWidth} height={result.Image.PixelHeight} px");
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
            _settingsWindow?.Close();
        }
        catch (Exception ex)
        {
            AppLog.Error("close settings before exit failed", ex);
        }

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

        try
        {
            _settingsWindow?.Close();
        }
        catch (Exception ex)
        {
            AppLog.Error("close settings in OnExit failed", ex);
        }

        _settingsWindow = null;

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

        _pinManager?.CloseAll();
        _pinManager = null;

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
