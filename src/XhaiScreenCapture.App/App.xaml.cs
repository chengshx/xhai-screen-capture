using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using CoreThemeMode = XhaiScreenCapture.Core.Ui.ThemeMode;
using CoreThemeModes = XhaiScreenCapture.Core.Ui.ThemeModes;
using XhaiScreenCapture.App.Autostart;
using XhaiScreenCapture.App.Capture;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Gif;
using XhaiScreenCapture.App.History;
using XhaiScreenCapture.App.Hotkey;
using XhaiScreenCapture.App.Interop;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.App.Rendering;
using XhaiScreenCapture.App.Ocr;
using XhaiScreenCapture.App.Overlay;
using XhaiScreenCapture.App.Pinning;
using XhaiScreenCapture.App.Qr;
using XhaiScreenCapture.App.Settings;
using XhaiScreenCapture.App.Storage;
using XhaiScreenCapture.App.Tray;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.App.Windows;
using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Autostart;
using XhaiScreenCapture.Core.Display;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Gif;
using XhaiScreenCapture.Core.History;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Pinning;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.Core.Upgrade;

namespace XhaiScreenCapture;

/// <summary>
/// 应用入口：单实例 Mutex、消息窗口、托盘、全局热键、设置、截图会话生命周期。
/// 无主窗口，ShutdownMode=OnExplicitShutdown，由托盘“退出”结束进程。
/// 带 --autostart 启动（开机自启）时静默常驻托盘：不弹设置、不弹气泡/提示框（警告只写日志）。
/// </summary>
public partial class XhaiApp : System.Windows.Application
{
    private const int HotkeyId = 0x5848; // 'XH' 截图（选区/延时）
    private const int FullscreenHotkeyId = 0x5849; // 'XH' + 1 全屏截图（v0.14）
    private const int FixedRegionHotkeyId = 0x584B; // 'XH' + 3 固定区域截图（v0.16；0x584A 由 HotkeyProbe 使用）
    private const int QuickSaveHotkeyId = 0x584C; // 'XH' + 4 截图并保存（v0.18）
    private const int QuickPinHotkeyId = 0x584D; // 'XH' + 5 截图并贴图（v0.18）
    private const int QuickOcrHotkeyId = 0x584E; // 'XH' + 6 截图并 OCR（v0.18）
    private const int GifHotkeyId = 0x584F; // 'XH' + 7 GIF 录屏（v0.22）
    private const string InstanceMutexName = @"Local\XhaiScreenCapture.SingleInstance";

    private enum CaptureKind
    {
        Region,
        Fullscreen,
        FixedRegion,
        QuickSave,
        QuickPin,
        QuickOcr,
        Gif,
    }

    private Mutex? _instanceMutex;
    private bool _ownsMutex;
    private HwndSource? _messageSource;
    private TrayIcon? _tray;
    private CaptureSession? _session;
    private PinManager? _pinManager;
    private SettingsWindow? _settingsWindow;
    private HistoryWindow? _historyWindow;
    private ScreenshotHistoryStore? _historyStore;
    private SettingsStore? _settingsStore;
    private SettingsApplyResult? _lastSettingsApplyResult;
    private AppSettings _settings = AppSettings.Default;
    private bool _hotkeyRegistered;
    private HotkeyGesture _hotkey = HotkeyGesture.Default;
    private int _lastHotkeyError;
    private bool _fullscreenHotkeyRegistered;
    private HotkeyGesture? _fullscreenHotkey;
    private int _lastFullscreenHotkeyError;
    private bool _fixedRegionHotkeyRegistered;
    private HotkeyGesture? _fixedRegionHotkey;
    private int _lastFixedRegionHotkeyError;
    private bool _captureSaveHotkeyRegistered;
    private HotkeyGesture? _captureSaveHotkey;
    private int _lastCaptureSaveHotkeyError;
    private bool _capturePinHotkeyRegistered;
    private HotkeyGesture? _capturePinHotkey;
    private int _lastCapturePinHotkeyError;
    private bool _captureOcrHotkeyRegistered;
    private HotkeyGesture? _captureOcrHotkey;
    private int _lastCaptureOcrHotkeyError;
    private bool _gifHotkeyRegistered;
    private HotkeyGesture? _gifHotkey;
    private int _lastGifHotkeyError;
    private GifRecorderController? _gifRecorder;
    private CaptureCountdownWindow? _countdown;
    private bool _pinsHiddenForCapture;
    private bool _fullscreenCaptureBusy;
    private bool _silentStartup;
    private bool _exiting;
    private bool _pinsPersistedOnExit;
    private const int WmSettingChange = 0x001A;
    private DispatcherTimer? _themeWatchTimer;
    private CoreThemeMode _themeMode = CoreThemeMode.Light;
    private bool _effectiveDark;
    private bool _themeAppliedOnce;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // v0.20：AppPaths 必须在 AppLog.Initialize 之前初始化（便携模式日志改写到 exe 同目录 XhaiScreenCapture-data）。
        AppPaths.Initialize();
        AppLog.Initialize();
        AppLog.Info($"paths portable={AppPaths.IsPortable} exeDir=\"{AppPaths.ExeDirectory}\" root=\"{AppPaths.RootDirectory}\" settings=\"{AppPaths.SettingsPath}\" log=\"{AppPaths.LogPath}\" history=\"{AppPaths.HistoryDirectory}\" pins=\"{AppPaths.PinsDirectory}\" actions=\"{AppPaths.ActionsDirectory}\"");
        ApplyThemeForEarlyDialogs();
        DispatcherUnhandledException += (_, args) => AppLog.Error("dispatcher-unhandled", args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) => AppLog.Error("appdomain-unhandled", args.ExceptionObject as Exception);
        UiFontService.EnsureDefault();

        _silentStartup = AutostartCommand.HasAutostartArgument(e.Args);
        CaptureUpdateLaunchArgs(e.Args);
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
                    Loc.F($"{AppBrand.Name}已在运行。\n\n按热键开始截图，或双击任务栏托盘图标打开设置，右键托盘图标选择“截图 / 设置… / 退出”。"),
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
                AppDialog.Show(Loc.F($"{AppBrand.Name}启动失败：\n") + ex.Message, AppBrand.Name, AppDialogKind.Error);
            }

            Shutdown(1);
        }
    }

    /// <summary>v0.20：在单实例检测/启动失败提示等早期 AppDialog 之前按已保存 themeMode 应用主题，确保消息框也随主题着色。</summary>
    private void ApplyThemeForEarlyDialogs()
    {
        try
        {
            string path = GetSettingsPath();
            if (!File.Exists(path))
            {
                return;
            }

            SettingsParseResult parsed = SettingsCodec.Parse(File.ReadAllText(path));
            Loc.SetLanguage(Enum.IsDefined(parsed.Settings.UiLanguage) ? parsed.Settings.UiLanguage : UiLanguage.ZhCn);
            CoreThemeMode mode = Enum.IsDefined(parsed.Settings.ThemeMode) ? parsed.Settings.ThemeMode : CoreThemeMode.Light;
            AppTheme.ApplyTheme(ResolveEffectiveDark(mode));
        }
        catch (Exception ex)
        {
            AppLog.Error("apply theme before early dialogs failed", ex);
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
        Loc.SetLanguage(Enum.IsDefined(_settings.UiLanguage) ? _settings.UiLanguage : UiLanguage.ZhCn);
        AppLog.Info($"settings loaded path=\"{_settingsStore.FilePath}\" existed={settingsLoad.FileExisted} usedDefaults={settingsLoad.UsedDefaults} warnings={settingsLoad.Warnings.Count}");
        string? warning = settingsLoad.WarningText;
        if (!string.IsNullOrEmpty(warning))
        {
            AppLog.Info($"startup-warning: {warning.Replace('\n', ' ')}");
        }

        _themeMode = Enum.IsDefined(_settings.ThemeMode) ? _settings.ThemeMode : CoreThemeMode.Light;
        ApplyThemeForMode(_themeMode, "startup", forceLog: true);

        UiFontService.Apply(_settings.UiFont);
        AppLog.Info($"autostart registry-enabled={AutostartManager.IsEnabled()} settings-autostart={_settings.Autostart} host-framework-dependent={AutostartManager.IsFrameworkDependentHost()}");
        _historyStore = new ScreenshotHistoryStore(GetHistoryDirectoryPath());
        AppLog.Info($"history configured dir=\"{_historyStore.DirectoryPath}\" enabled={_settings.HistoryEnabled} maxEntries={_historyStore.MaxEntries}");
        _pinManager = EnsurePinManager();

        (HotkeyGesture gesture, string? cliWarning, string hotkeySource) = ResolveHotkey(args, _settings.Hotkey);
        warning = CombineWarnings(warning, cliWarning);
        _hotkey = gesture;
        AppLog.Info($"hotkey configured={gesture.ToDisplayString()} mods=0x{gesture.ToWin32Modifiers():X} vk=0x{gesture.VirtualKey:X2} source={hotkeySource}");

        (HotkeyGesture? fullscreenGesture, string? fullscreenWarning) = ResolveFullscreenHotkey(_settings.FullscreenHotkey);
        warning = CombineWarnings(warning, fullscreenWarning);
        _fullscreenHotkey = fullscreenGesture;
        AppLog.Info(fullscreenGesture is HotkeyGesture fs
            ? $"fullscreen-hotkey configured={fs.ToDisplayString()} mods=0x{fs.ToWin32Modifiers():X} vk=0x{fs.VirtualKey:X2} source=settings"
            : "fullscreen-hotkey configured=disabled source=settings");

        (HotkeyGesture? fixedRegionGesture, string? fixedRegionWarning) = ResolveFixedRegionHotkey(_settings.FixedRegionHotkey);
        warning = CombineWarnings(warning, fixedRegionWarning);
        _fixedRegionHotkey = fixedRegionGesture;
        AppLog.Info(fixedRegionGesture is HotkeyGesture fg
            ? $"fixed-region-hotkey configured={fg.ToDisplayString()} mods=0x{fg.ToWin32Modifiers():X} vk=0x{fg.VirtualKey:X2} source=settings"
            : "fixed-region-hotkey configured=disabled source=settings");

        (HotkeyGesture? captureSaveGesture, string? captureSaveWarning) = ResolveOptionalHotkey(_settings.CaptureSaveHotkey, AppSettings.DefaultCaptureSaveHotkey, Loc.T("截图并保存"));
        warning = CombineWarnings(warning, captureSaveWarning);
        _captureSaveHotkey = captureSaveGesture;
        AppLog.Info(captureSaveGesture is HotkeyGesture csg
            ? $"quick-save-hotkey configured={csg.ToDisplayString()} mods=0x{csg.ToWin32Modifiers():X} vk=0x{csg.VirtualKey:X2} source=settings"
            : "quick-save-hotkey configured=disabled source=settings");

        (HotkeyGesture? capturePinGesture, string? capturePinWarning) = ResolveOptionalHotkey(_settings.CapturePinHotkey, AppSettings.DefaultCapturePinHotkey, Loc.T("截图并贴图"));
        warning = CombineWarnings(warning, capturePinWarning);
        _capturePinHotkey = capturePinGesture;
        AppLog.Info(capturePinGesture is HotkeyGesture cpg
            ? $"quick-pin-hotkey configured={cpg.ToDisplayString()} mods=0x{cpg.ToWin32Modifiers():X} vk=0x{cpg.VirtualKey:X2} source=settings"
            : "quick-pin-hotkey configured=disabled source=settings");

        (HotkeyGesture? captureOcrGesture, string? captureOcrWarning) = ResolveOptionalHotkey(_settings.CaptureOcrHotkey, AppSettings.DefaultCaptureOcrHotkey, Loc.T("截图并 OCR"));
        warning = CombineWarnings(warning, captureOcrWarning);
        _captureOcrHotkey = captureOcrGesture;
        AppLog.Info(captureOcrGesture is HotkeyGesture cog
            ? $"quick-ocr-hotkey configured={cog.ToDisplayString()} mods=0x{cog.ToWin32Modifiers():X} vk=0x{cog.VirtualKey:X2} source=settings"
            : "quick-ocr-hotkey configured=disabled source=settings");

        (HotkeyGesture? gifGesture, string? gifWarning) = ResolveOptionalHotkey(_settings.GifHotkey, AppSettings.DefaultGifHotkey, Loc.T("GIF 录屏"));
        warning = CombineWarnings(warning, gifWarning);
        _gifHotkey = gifGesture;
        AppLog.Info(gifGesture is HotkeyGesture gg
            ? $"gif-hotkey configured={gg.ToDisplayString()} mods=0x{gg.ToWin32Modifiers():X} vk=0x{gg.VirtualKey:X2} source=settings"
            : "gif-hotkey configured=disabled source=settings");

        _tray = new TrayIcon(
            _messageSource.Handle,
            onCapture: () => Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.Region, "tray", startTimestamp: null)), DispatcherPriority.Input),
            onDelayedCapture: () => Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.Region, "tray-delay", startTimestamp: null)), DispatcherPriority.Input),
            onHistory: () => Dispatcher.BeginInvoke(new Action(OpenHistoryWindow)),
            onSettings: () => Dispatcher.BeginInvoke(new Action(OpenSettingsWindow)),
            onExit: () => Dispatcher.BeginInvoke(new Action(ExitApplication)),
            onCancelPinClickThrough: () => Dispatcher.BeginInvoke(new Action(CancelPinClickThrough)),
            onGif: () => Dispatcher.BeginInvoke(new Action(HandleGifRequestFromTray), DispatcherPriority.Input),
            onCheckUpdate: () => Dispatcher.BeginInvoke(new Action(() => _ = CheckForUpdatesFromTrayAsync()), DispatcherPriority.Input));

        _tray.Install(AppBrand.TrayTooltip(gesture.ToDisplayString()), gesture.ToDisplayString());
        _tray.SetGifHotkeyLabel(_gifHotkey?.ToDisplayString());
        _tray.SetDelaySeconds(_settings.CaptureDelaySeconds);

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
                warning = CombineWarnings(warning, Loc.F($"自定义热键 {attempted} 注册失败（{DescribeHotkeyError(firstError)}），已回退为默认热键 {_hotkey.ToDisplayString()}。"));
            }
            else
            {
                _hotkey = gesture;
                UpdateTrayHotkeyUi();
                warning = CombineWarnings(warning, Loc.F($"热键 {attempted} 注册失败（{DescribeHotkeyError(firstError)}），可能已被其他程序占用。\n请使用托盘菜单“截图”，或在托盘菜单“设置…”中更换热键。"));
            }
        }

        // v0.14 全屏截图热键：主热键注册完成后独立注册/失败提示，不崩且不影响主热键。
        if (_fullscreenHotkey is HotkeyGesture fsGesture)
        {
            if (TryRegisterFullscreenHotkey(fsGesture))
            {
                AppLog.Info($"fullscreen-hotkey ready gesture={fsGesture.ToDisplayString()}");
            }
            else
            {
                _fullscreenHotkeyRegistered = false;
                warning = CombineWarnings(warning, Loc.F($"全屏截图热键 {fsGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(_lastFullscreenHotkeyError)}），可能已被其他程序占用。\n可在托盘“设置…”中更换全屏热键或留空禁用。"));
            }
        }

        // v0.16 固定区域截图热键：独立注册/失败提示，不影响主热键与全屏热键。
        if (_fixedRegionHotkey is HotkeyGesture fixedGesture)
        {
            if (TryRegisterFixedRegionHotkey(fixedGesture))
            {
                AppLog.Info($"fixed-region-hotkey ready gesture={fixedGesture.ToDisplayString()}");
            }
            else
            {
                _fixedRegionHotkeyRegistered = false;
                warning = CombineWarnings(warning, Loc.F($"固定区域截图热键 {fixedGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(_lastFixedRegionHotkeyError)}），可能已被其他程序占用。\n可在托盘“设置…”中更换固定区域热键或留空禁用。"));
            }
        }

        // v0.18 三个快捷动作热键：与现有热键两两不重复；冲突/占用时跳过并提示，不影响其它热键。
        if (_captureSaveHotkey is HotkeyGesture quickSaveGesture)
        {
            HotkeyConflict? conflict = HotkeySetRules.FindConflictForSlot(
                HotkeySlot.QuickSave,
                _hotkey,
                _fullscreenHotkey,
                _fixedRegionHotkey,
                _captureSaveHotkey,
                _capturePinHotkey,
                _captureOcrHotkey,
                _gifHotkey);
            if (conflict is not null)
            {
                warning = CombineWarnings(warning, conflict.Message + Loc.T("截图并保存热键已跳过注册，请在托盘“设置…”中更换。"));
            }
            else if (TryRegisterCaptureSaveHotkey(quickSaveGesture))
            {
                AppLog.Info($"quick-save-hotkey ready gesture={quickSaveGesture.ToDisplayString()}");
            }
            else
            {
                _captureSaveHotkeyRegistered = false;
                warning = CombineWarnings(warning, Loc.F($"截图并保存热键 {quickSaveGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(_lastCaptureSaveHotkeyError)}），可能已被其他程序占用。\n可在托盘“设置…”中更换截图并保存热键或留空禁用。"));
            }
        }

        if (_capturePinHotkey is HotkeyGesture quickPinGesture)
        {
            HotkeyConflict? conflict = HotkeySetRules.FindConflictForSlot(
                HotkeySlot.QuickPin,
                _hotkey,
                _fullscreenHotkey,
                _fixedRegionHotkey,
                _captureSaveHotkey,
                _capturePinHotkey,
                _captureOcrHotkey,
                _gifHotkey);
            if (conflict is not null)
            {
                warning = CombineWarnings(warning, conflict.Message + Loc.T("截图并贴图热键已跳过注册，请在托盘“设置…”中更换。"));
            }
            else if (TryRegisterCapturePinHotkey(quickPinGesture))
            {
                AppLog.Info($"quick-pin-hotkey ready gesture={quickPinGesture.ToDisplayString()}");
            }
            else
            {
                _capturePinHotkeyRegistered = false;
                warning = CombineWarnings(warning, Loc.F($"截图并贴图热键 {quickPinGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(_lastCapturePinHotkeyError)}），可能已被其他程序占用。\n可在托盘“设置…”中更换截图并贴图热键或留空禁用。"));
            }
        }

        if (_captureOcrHotkey is HotkeyGesture quickOcrGesture)
        {
            HotkeyConflict? conflict = HotkeySetRules.FindConflictForSlot(
                HotkeySlot.QuickOcr,
                _hotkey,
                _fullscreenHotkey,
                _fixedRegionHotkey,
                _captureSaveHotkey,
                _capturePinHotkey,
                _captureOcrHotkey,
                _gifHotkey);
            if (conflict is not null)
            {
                warning = CombineWarnings(warning, conflict.Message + Loc.T("截图并 OCR 热键已跳过注册，请在托盘“设置…”中更换。"));
            }
            else if (TryRegisterCaptureOcrHotkey(quickOcrGesture))
            {
                AppLog.Info($"quick-ocr-hotkey ready gesture={quickOcrGesture.ToDisplayString()}");
            }
            else
            {
                _captureOcrHotkeyRegistered = false;
                warning = CombineWarnings(warning, Loc.F($"截图并 OCR 热键 {quickOcrGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(_lastCaptureOcrHotkeyError)}），可能已被其他程序占用。\n可在托盘“设置…”中更换截图并 OCR 热键或留空禁用。"));
            }
        }

        // v0.22：GIF 录屏热键（与其他 7 个热键两两不重复）；占用/冲突只提示不崩溃。
        if (_gifHotkey is HotkeyGesture gifRegisterGesture)
        {
            HotkeyConflict? conflict = HotkeySetRules.FindConflictForSlot(
                HotkeySlot.Gif,
                _hotkey,
                _fullscreenHotkey,
                _fixedRegionHotkey,
                _captureSaveHotkey,
                _capturePinHotkey,
                _captureOcrHotkey,
                _gifHotkey);
            if (conflict is not null)
            {
                warning = CombineWarnings(warning, conflict.Message + Loc.T("GIF 录屏热键已跳过注册，请在托盘“设置…”中更换。"));
            }
            else if (TryRegisterGifHotkey(gifRegisterGesture))
            {
                AppLog.Info($"gif-hotkey ready gesture={gifRegisterGesture.ToDisplayString()}");
            }
            else
            {
                _gifHotkeyRegistered = false;
                warning = CombineWarnings(warning, Loc.F($"GIF 录屏热键 {gifRegisterGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(_lastGifHotkeyError)}），可能已被其他程序占用。\n可在托盘“设置…”中更换 GIF 录屏热键或留空禁用。"));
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

        // v0.17：启动时恢复上次退出保存的贴图（默认开；索引损坏/缺图容错，仅记录警告）。
        if (_settings.RestorePinsOnStartup)
        {
            try
            {
                var pinStore = new PinStateStore(GetPinsDirectoryPath());
                int restored = _pinManager.RestoreFromStore(pinStore);
                AppLog.Info($"pins startup-restore enabled=True restored={restored} dir=\"{pinStore.DirectoryPath}\"");
            }
            catch (Exception ex)
            {
                AppLog.Error("pins startup restore failed", ex);
            }
        }
        else
        {
            AppLog.Info("pins startup-restore skipped reason=disabled");
        }

        AppLog.Info($"v0.17 settings ocrLanguage={OcrLanguageModes.ToSettingsValue(_settings.OcrLanguage)} restorePinsOnStartup={_settings.RestorePinsOnStartup}");
        AppLog.Info($"v0.18 settings saveFormat={SaveFormats.ToSettingsValue(_settings.SaveFormat)} imageQuality={ImageQualities.ToSettingsValue(_settings.ImageQuality)} captureSaveHotkey={(string.IsNullOrEmpty(_settings.CaptureSaveHotkey) ? "<disabled>" : _settings.CaptureSaveHotkey)} capturePinHotkey={(string.IsNullOrEmpty(_settings.CapturePinHotkey) ? "<disabled>" : _settings.CapturePinHotkey)} captureOcrHotkey={(string.IsNullOrEmpty(_settings.CaptureOcrHotkey) ? "<disabled>" : _settings.CaptureOcrHotkey)}");
        AppLog.Info($"v0.20 settings themeMode={CoreThemeModes.ToSettingsValue(_settings.ThemeMode)}");
        AppLog.Info($"v0.21 settings uiLanguage={UiLanguages.ToSettingsValue(Enum.IsDefined(_settings.UiLanguage) ? _settings.UiLanguage : UiLanguage.ZhCn)}");
        AppLog.Info($"v0.22 settings gifHotkey={(string.IsNullOrEmpty(_settings.GifHotkey) ? "<disabled>" : _settings.GifHotkey)} gifFps={_settings.GifFps} gifMaxSeconds={_settings.GifMaxSeconds} gifScale={_settings.GifScalePercent}");
        AppLog.Info($"v0.23 settings autoUpdateCheck={_settings.AutoUpdateCheck} updateFeedSource={(string.IsNullOrEmpty(_settings.UpdateFeedUrl) ? "default" : "custom")} updateFeedUrlChars={_settings.UpdateFeedUrl.Length} updateSkippedVersion=\"{(string.IsNullOrEmpty(_settings.UpdateSkippedVersion) ? "<none>" : _settings.UpdateSkippedVersion)}\" lastUpdateCheck=\"{(string.IsNullOrEmpty(_settings.LastUpdateCheck) ? "<never>" : _settings.LastUpdateCheck)}\"");
        AppLog.Info($"v0.24 settings customColor=\"{_settings.CustomColor}\" recentCustomColors=\"{_settings.RecentCustomColors}\"");

        InitializeUpdateFeature();
        AppLog.Info($"v0.19 settings customCommandEnabled={_settings.CustomCommandEnabled} customCommandTrigger={ActionTriggers.ToSettingsValue(_settings.CustomCommandTrigger)} {ActionLogFields.CommandSummary(_settings.CustomCommand)} imageHostEnabled={_settings.ImageHostEnabled} imageHostTrigger={ActionTriggers.ToSettingsValue(_settings.ImageHostTrigger)} imageHostField={_settings.ImageHostField} imageHostLinkPath={(string.IsNullOrEmpty(_settings.ImageHostLinkPath) ? "<body>" : _settings.ImageHostLinkPath)} {ActionLogFields.UrlSummary(_settings.ImageHostUrl)} {ActionLogFields.HeadersSummary(_settings.ImageHostHeaders)}");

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

        _tray.SetGifHotkeyLabel(_gifHotkey?.ToDisplayString());
        _tray.SetDelaySeconds(_settings.CaptureDelaySeconds);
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

    private bool TryRegisterFullscreenHotkey(HotkeyGesture gesture)
    {
        if (_messageSource is null)
        {
            return false;
        }

        if (_fullscreenHotkeyRegistered)
        {
            NativeMethods.UnregisterHotKey(_messageSource.Handle, FullscreenHotkeyId);
            _fullscreenHotkeyRegistered = false;
        }

        Marshal.SetLastPInvokeError(0);
        bool ok = NativeMethods.RegisterHotKey(_messageSource.Handle, FullscreenHotkeyId, gesture.ToWin32Modifiers(), (uint)gesture.VirtualKey);
        _lastFullscreenHotkeyError = ok ? 0 : Marshal.GetLastWin32Error();
        _fullscreenHotkeyRegistered = ok;
        AppLog.Info($"fullscreen-hotkey register gesture={gesture.ToDisplayString()} ok={ok} err={_lastFullscreenHotkeyError}");
        return ok;
    }

    private bool TryRegisterFixedRegionHotkey(HotkeyGesture gesture)
    {
        if (_messageSource is null)
        {
            return false;
        }

        if (_fixedRegionHotkeyRegistered)
        {
            NativeMethods.UnregisterHotKey(_messageSource.Handle, FixedRegionHotkeyId);
            _fixedRegionHotkeyRegistered = false;
        }

        Marshal.SetLastPInvokeError(0);
        bool ok = NativeMethods.RegisterHotKey(_messageSource.Handle, FixedRegionHotkeyId, gesture.ToWin32Modifiers(), (uint)gesture.VirtualKey);
        _lastFixedRegionHotkeyError = ok ? 0 : Marshal.GetLastWin32Error();
        _fixedRegionHotkeyRegistered = ok;
        AppLog.Info($"fixed-region-hotkey register gesture={gesture.ToDisplayString()} ok={ok} err={_lastFixedRegionHotkeyError}");
        return ok;
    }

    private static (HotkeyGesture? Gesture, string? Warning) ResolveFixedRegionHotkey(string? settingsValue) =>
        ResolveOptionalHotkey(settingsValue, AppSettings.DefaultFixedRegionHotkey, Loc.T("固定区域截图"));

    private static (HotkeyGesture? Gesture, string? Warning) ResolveGifHotkey(string? settingsValue) =>
        ResolveOptionalHotkey(settingsValue, AppSettings.DefaultGifHotkey, Loc.T("GIF 录屏"));

    private bool TryRegisterGifHotkey(HotkeyGesture gesture)
    {
        UnregisterHotkeyId(GifHotkeyId, ref _gifHotkeyRegistered);
        bool ok = TryRegisterQuickHotkey(GifHotkeyId, gesture, "gif-hotkey", out _lastGifHotkeyError);
        _gifHotkeyRegistered = ok;
        return ok;
    }

    private bool TryRegisterQuickHotkey(int id, HotkeyGesture gesture, string logName, out int error)
    {
        if (_messageSource is null)
        {
            error = 0;
            return false;
        }

        NativeMethods.UnregisterHotKey(_messageSource.Handle, id);
        Marshal.SetLastPInvokeError(0);
        bool ok = NativeMethods.RegisterHotKey(_messageSource.Handle, id, gesture.ToWin32Modifiers(), (uint)gesture.VirtualKey);
        error = ok ? 0 : Marshal.GetLastWin32Error();
        AppLog.Info($"{logName} register gesture={gesture.ToDisplayString()} ok={ok} err={error}");
        return ok;
    }

    private bool TryRegisterCaptureSaveHotkey(HotkeyGesture gesture)
    {
        UnregisterHotkeyId(QuickSaveHotkeyId, ref _captureSaveHotkeyRegistered);
        bool ok = TryRegisterQuickHotkey(QuickSaveHotkeyId, gesture, "quick-save-hotkey", out _lastCaptureSaveHotkeyError);
        _captureSaveHotkeyRegistered = ok;
        return ok;
    }

    private bool TryRegisterCapturePinHotkey(HotkeyGesture gesture)
    {
        UnregisterHotkeyId(QuickPinHotkeyId, ref _capturePinHotkeyRegistered);
        bool ok = TryRegisterQuickHotkey(QuickPinHotkeyId, gesture, "quick-pin-hotkey", out _lastCapturePinHotkeyError);
        _capturePinHotkeyRegistered = ok;
        return ok;
    }

    private bool TryRegisterCaptureOcrHotkey(HotkeyGesture gesture)
    {
        UnregisterHotkeyId(QuickOcrHotkeyId, ref _captureOcrHotkeyRegistered);
        bool ok = TryRegisterQuickHotkey(QuickOcrHotkeyId, gesture, "quick-ocr-hotkey", out _lastCaptureOcrHotkeyError);
        _captureOcrHotkeyRegistered = ok;
        return ok;
    }

    private void UnregisterHotkeyId(int id, ref bool registered)
    {
        if (registered && _messageSource is not null)
        {
            NativeMethods.UnregisterHotKey(_messageSource.Handle, id);
            registered = false;
        }
    }

    private static (HotkeyGesture? Gesture, string? Warning) ResolveFullscreenHotkey(string? settingsValue) =>
        ResolveOptionalHotkey(settingsValue, AppSettings.DefaultFullscreenHotkey, Loc.T("全屏截图"));

    private static (HotkeyGesture? Gesture, string? Warning) ResolveOptionalHotkey(string? settingsValue, string defaultHotkey, string label)
    {
        if (string.IsNullOrWhiteSpace(settingsValue))
        {
            return (null, null);
        }

        if (HotkeyGesture.TryParse(settingsValue, out HotkeyGesture parsed, out _))
        {
            return (parsed, null);
        }

        HotkeyGesture.TryParse(defaultHotkey, out HotkeyGesture fallback, out _);
        return (fallback, Loc.F($"{label}热键配置无效，已回退默认 {defaultHotkey}。"));
    }

    private static string DescribeHotkeyError(int error) => error == 1409
        ? Loc.T("错误 1409：热键已被占用")
        : Loc.F($"Win32 错误 {error}");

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

            string warning = Loc.F($"命令行 --hotkey 无效：{error} 已使用设置热键 {settingsGesture.ToDisplayString()}。");
            return (settingsGesture, warning, "settings-fallback");
        }

        return settingsHotkey == AppSettings.DefaultHotkey
            ? (settingsGesture, null, "default/settings")
            : (settingsGesture, null, "settings");
    }

    private static string GetSettingsPath() => AppPaths.SettingsPath;

    private static bool ReadSystemPrefersDark()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                writable: false);
            object? raw = key?.GetValue("AppsUseLightTheme");
            if (raw is null)
            {
                return false;
            }

            return Convert.ToInt32(raw, CultureInfo.InvariantCulture) == 0;
        }
        catch (Exception ex)
        {
            AppLog.Error("read AppsUseLightTheme failed", ex);
            return false;
        }
    }

    private bool ResolveEffectiveDark(CoreThemeMode mode) => mode switch
    {
        CoreThemeMode.Dark => true,
        CoreThemeMode.System => ReadSystemPrefersDark(),
        _ => false,
    };

    private void ApplyThemeForMode(CoreThemeMode mode, string reason, bool forceLog = false)
    {
        if (!Enum.IsDefined(mode))
        {
            mode = CoreThemeMode.Light;
        }

        _themeMode = mode;
        bool systemDark = ReadSystemPrefersDark();
        bool dark = mode switch
        {
            CoreThemeMode.Dark => true,
            CoreThemeMode.System => systemDark,
            _ => false,
        };
        bool wasApplied = _themeAppliedOnce;
        bool previousDark = _effectiveDark;
        AppTheme.ApplyTheme(dark);
        _effectiveDark = dark;
        _themeAppliedOnce = true;
        UpdateThemeWatchTimer();
        if (forceLog || !wasApplied || previousDark != dark)
        {
            AppLog.Info($"theme mode={CoreThemeModes.ToSettingsValue(mode)} effective={(dark ? "dark" : "light")} systemPrefersDark={systemDark} reason={reason}");
        }
    }

    private void UpdateThemeWatchTimer()
    {
        if (_themeMode != CoreThemeMode.System)
        {
            _themeWatchTimer?.Stop();
            return;
        }

        if (_themeWatchTimer is null)
        {
            _themeWatchTimer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(800),
            };
            _themeWatchTimer.Tick += (_, _) => CheckSystemThemeChange("timer");
        }

        _themeWatchTimer.Start();
    }

    private void CheckSystemThemeChange(string reason)
    {
        if (_themeMode != CoreThemeMode.System || _exiting)
        {
            return;
        }

        bool dark = ReadSystemPrefersDark();
        if (dark != _effectiveDark)
        {
            ApplyThemeForMode(CoreThemeMode.System, reason);
        }
    }

    private void StopThemeWatchTimer()
    {
        if (_themeWatchTimer is null)
        {
            return;
        }

        _themeWatchTimer.Stop();
        _themeWatchTimer = null;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            long timestamp = Stopwatch.GetTimestamp();
            AppLog.Info("event=hotkey");
            // 先让消息钩子返回，再在 UI 线程立即开始捕获与展示，尽量压低延迟。
            Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.Region, "hotkey", timestamp)), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == FullscreenHotkeyId)
        {
            handled = true;
            long timestamp = Stopwatch.GetTimestamp();
            AppLog.Info("event=fullscreen-hotkey");
            Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.Fullscreen, "fullscreen-hotkey", timestamp)), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == FixedRegionHotkeyId)
        {
            handled = true;
            long timestamp = Stopwatch.GetTimestamp();
            AppLog.Info("event=fixed-region-hotkey");
            Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.FixedRegion, "fixed-region-hotkey", timestamp)), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == QuickSaveHotkeyId)
        {
            handled = true;
            long timestamp = Stopwatch.GetTimestamp();
            AppLog.Info("event=quick-save-hotkey");
            Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.QuickSave, "quick-save-hotkey", timestamp)), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == QuickPinHotkeyId)
        {
            handled = true;
            long timestamp = Stopwatch.GetTimestamp();
            AppLog.Info("event=quick-pin-hotkey");
            Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.QuickPin, "quick-pin-hotkey", timestamp)), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == QuickOcrHotkeyId)
        {
            handled = true;
            long timestamp = Stopwatch.GetTimestamp();
            AppLog.Info("event=quick-ocr-hotkey");
            Dispatcher.BeginInvoke(new Action(() => BeginCaptureRequest(CaptureKind.QuickOcr, "quick-ocr-hotkey", timestamp)), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == GifHotkeyId)
        {
            handled = true;
            AppLog.Info("event=gif-hotkey");
            Dispatcher.BeginInvoke(new Action(HandleGifHotkey), DispatcherPriority.Input);
        }
        else if (msg == NativeMethods.WM_TRAYICON)
        {
            _tray?.HandleMessage(msg, wParam, lParam, ref handled);
        }
        else if (msg == WmSettingChange)
        {
            Dispatcher.BeginInvoke(new Action(() => CheckSystemThemeChange("settingchange")), DispatcherPriority.Background);
        }
        else if (msg == NativeMethods.WM_DISPLAYCHANGE)
        {
            // 消息窗口通常收不到广播；覆盖窗口各自在 OverlayWndProc 中处理。这里兜底记录并取消会话。
            AppLog.Info("event=display-change window=message");
            _session?.NotifyDisplayChanged("message-window");
        }

        return IntPtr.Zero;
    }

    // ------------------------------------------------------------------ v0.22 GIF 录屏

    private void HandleGifHotkey()
    {
        if (_exiting)
        {
            return;
        }

        if (_gifRecorder is { IsActive: true } activeRecorder)
        {
            AppLog.Info("event=gif-hotkey action=stop-save");
            activeRecorder.StopAndSave("hotkey");
            return;
        }

        if (_countdown is not null)
        {
            AppLog.Info("event=gif-hotkey ignored reason=countdown-active");
            return;
        }

        BeginGifRequest("gif-hotkey");
    }

    private void HandleGifRequestFromTray()
    {
        if (_exiting)
        {
            return;
        }

        if (_gifRecorder is { IsActive: true } activeRecorder)
        {
            AppLog.Info("event=gif-tray action=stop-save");
            activeRecorder.StopAndSave("tray");
            return;
        }

        if (_countdown is not null)
        {
            AppLog.Info("event=gif-tray ignored reason=countdown-active");
            return;
        }

        BeginGifRequest("tray-gif");
    }

    private void BeginGifRequest(string trigger)
    {
        if (_exiting)
        {
            return;
        }

        if (_countdown is not null)
        {
            AppLog.Info($"event=gif-ignored trigger={trigger} reason=countdown-active");
            return;
        }

        if (_session is not null)
        {
            AppLog.Info($"event=gif-ignored trigger={trigger} reason=session-active");
            return;
        }

        if (_fullscreenCaptureBusy)
        {
            AppLog.Info($"event=gif-ignored trigger={trigger} reason=fullscreen-busy");
            return;
        }

        StartGifSelection(trigger);
    }

    private void StartGifSelection(string trigger)
    {
        CaptureSession? session = null;
        long startTimestamp = Stopwatch.GetTimestamp();
        try
        {
            AppLog.Info($"event=gif-select-start trigger={trigger} includeCursor={_settings.IncludeCursor} hidePins={_settings.HidePinsOnCapture}");
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            MonitorEnumerator.LogMonitors(monitors);
            var layout = new MonitorLayout(monitors);
            HidePinsIfEnabled("gif-select");
            List<FrozenFrame> frames = ScreenCapturer.CaptureAll(monitors, _settings.IncludeCursor);
            if (frames.Any(f => !f.Captured))
            {
                AppLog.Error("部分显示器截屏失败，GIF 选区使用黑色占位。");
            }

            CaptureOptions options = CaptureOptions.FromSettings(_settings, OnOverlayCustomColorChanged);
            session = new CaptureSession(
                layout,
                frames,
                options,
                startTimestamp,
                OnSessionCompleted,
                OnSessionCanceled,
                message => _tray?.ShowBalloon(AppBrand.Name, message, warning: true),
                message => _tray?.ShowBalloon(AppBrand.Name, message, warning: false),
                gifSelectionMode: true,
                onGifRegionSelected: (selection, windowTitle, appName) => OnGifRegionSelected(selection, windowTitle, appName, trigger));
            _session = session;
            session.Show();
            AppLog.Info($"event=gif-select-shown windows={layout.Count} trigger={trigger} elapsed_ms={ElapsedMs(startTimestamp):0.0}");
        }
        catch (Exception ex)
        {
            AppLog.Error("gif selection start failed", ex);
            if (session is not null)
            {
                try
                {
                    session.Cancel();
                }
                catch (Exception cancelException)
                {
                    AppLog.Error("gif selection cleanup failed", cancelException);
                }
            }

            if (ReferenceEquals(_session, session))
            {
                _session = null;
            }

            RestorePinsIfHidden("gif-select-error");
            _tray?.ShowBalloon(Loc.T("GIF 录屏失败"), Loc.T("无法启动 GIF 选区：") + ex.Message, warning: true);
        }
    }

    private void OnGifRegionSelected(PixelRect selection, string windowTitle, string appName, string trigger)
    {
        _session = null;
        AppLog.Info($"event=gif-region-selected selection=({selection.X},{selection.Y},{selection.Width},{selection.Height}) trigger={trigger} window=\"{windowTitle}\" app=\"{appName}\"");
        int delay = _settings.CaptureDelaySeconds;
        if (delay <= 0)
        {
            StartGifRecording(selection, windowTitle, appName, trigger);
            return;
        }

        MonitorInfo monitor;
        try
        {
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            var layout = new MonitorLayout(monitors);
            var center = new PixelPoint(selection.X + selection.Width / 2, selection.Y + selection.Height / 2);
            int index = Math.Clamp(layout.FindMonitorIndex(center), 0, monitors.Count - 1);
            monitor = monitors[index];
        }
        catch (Exception ex)
        {
            AppLog.Error("gif countdown monitor resolve failed", ex);
            StartGifRecording(selection, windowTitle, appName, trigger);
            return;
        }

        CaptureCountdownWindow? countdown = null;
        countdown = new CaptureCountdownWindow(
            delay,
            monitor,
            onFinished: _ =>
            {
                if (!ReferenceEquals(_countdown, countdown))
                {
                    return;
                }

                _countdown = null;
                AppLog.Info($"event=gif-countdown-finished trigger={trigger} delay={delay}");
                Dispatcher.BeginInvoke(
                    new Action(() => StartGifRecording(selection, windowTitle, appName, trigger)),
                    DispatcherPriority.ApplicationIdle);
            },
            onCanceled: reason =>
            {
                if (!ReferenceEquals(_countdown, countdown))
                {
                    return;
                }

                _countdown = null;
                AppLog.Info($"event=gif-countdown-canceled trigger={trigger} delay={delay} reason={reason}");
                RestorePinsIfHidden("gif-countdown-canceled");
            });
        _countdown = countdown;
        AppLog.Info($"event=gif-countdown-begin trigger={trigger} delay={delay} monitor={monitor.DeviceName}");
        try
        {
            countdown.Start();
        }
        catch (Exception ex)
        {
            _countdown = null;
            AppLog.Error("gif countdown start failed", ex);
            countdown.Cancel("start-failed");
            RestorePinsIfHidden("gif-countdown-error");
            _tray?.ShowBalloon(AppBrand.Name, Loc.T("无法显示延时倒计时，已取消本次 GIF 录制。"), warning: true);
        }
    }

    private void StartGifRecording(PixelRect selection, string windowTitle, string appName, string trigger)
    {
        if (_exiting || _gifRecorder is { IsActive: true })
        {
            RestorePinsIfHidden("gif-recording-skipped");
            return;
        }

        MonitorInfo monitor;
        try
        {
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            var layout = new MonitorLayout(monitors);
            var center = new PixelPoint(selection.X + selection.Width / 2, selection.Y + selection.Height / 2);
            monitor = monitors[Math.Clamp(layout.FindMonitorIndex(center), 0, monitors.Count - 1)];
        }
        catch (Exception ex)
        {
            AppLog.Error("gif monitor resolve failed", ex);
            RestorePinsIfHidden("gif-monitor-error");
            _tray?.ShowBalloon(Loc.T("GIF 录屏失败"), Loc.T("无法启动 GIF 录制：") + ex.Message, warning: true);
            return;
        }

        GifRecordingRequest request = new(
            selection,
            monitor,
            AppSettings.IsValidGifFps(_settings.GifFps) ? _settings.GifFps : AppSettings.DefaultGifFps,
            AppSettings.IsValidGifMaxSeconds(_settings.GifMaxSeconds) ? _settings.GifMaxSeconds : AppSettings.DefaultGifMaxSeconds,
            AppSettings.IsValidGifScalePercent(_settings.GifScalePercent) ? _settings.GifScalePercent : AppSettings.DefaultGifScalePercent,
            _settings.IncludeCursor,
            windowTitle,
            appName,
            trigger);
        GifRecorderController recorder = new(request);
        recorder.Completed += OnGifRecordingCompleted;
        recorder.Canceled += OnGifRecordingCanceled;
        _gifRecorder = recorder;
        try
        {
            recorder.Start();
        }
        catch (Exception ex)
        {
            _gifRecorder = null;
            AppLog.Error("gif recording start failed", ex);
            RestorePinsIfHidden("gif-start-error");
            _tray?.ShowBalloon(Loc.T("GIF 录屏失败"), Loc.T("无法启动 GIF 录制：") + ex.Message, warning: true);
        }
    }

    private void OnGifRecordingCanceled(string reason)
    {
        _gifRecorder = null;
        RestorePinsIfHidden("gif-canceled");
        AppLog.Info($"event=gif-recording-canceled reason={reason}");
    }

    private void OnGifRecordingCompleted(GifRecordingResult result)
    {
        _gifRecorder = null;
        RestorePinsIfHidden("gif-stopped");
        GifTimeline timeline = result.Timeline;
        if (timeline.Frames.Count == 0)
        {
            AppLog.Error($"gif failed reason=no-frames stop_reason={result.StopReason}");
            _tray?.ShowBalloon(Loc.T("GIF 录屏失败"), Loc.T("GIF 录制失败：未捕获到画面。"), warning: true);
            return;
        }

        try
        {
            byte[] gifBytes = GifEncoderService.Encode(timeline.Frames, timeline.Width, timeline.Height);
            BitmapSource firstFrameImage = GifEncoderService.CreateFrameBitmap(timeline.Frames[0].Bgra, timeline.Width, timeline.Height);
            byte[] firstFramePng = PngWriter.EncodeToBytes(firstFrameImage);
            string directory = CaptureNaming.ResolveSaveDirectory(_settings.SaveDirectory);
            Directory.CreateDirectory(directory);
            DateTime localTime = DateTime.Now;
            string fileName = CaptureNaming.FormatGifFileName(localTime, _settings.FileNameTemplate, CaptureNaming.NextSequence(), timeline.Width, timeline.Height, result.Request.WindowTitle, result.Request.AppName);
            string path = AutoActionPolicy.ResolveUniquePath(directory, fileName);
            string tempPath = path + ".tmp";
            try
            {
                File.WriteAllBytes(tempPath, gifBytes);
                File.Move(tempPath, path, overwrite: false);
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // ignore cleanup failure
                }

                throw;
            }

            long size = new FileInfo(path).Length;
            double durationMs = timeline.DurationMs;
            string durationText = GifRecordingRules.FormatElapsed(durationMs);
            double durationSeconds = durationMs / 1000.0;
            bool renamed = !string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase);
            AppLog.Info($"gif saved path=\"{path}\" WxH={timeline.Width}x{timeline.Height} frames={timeline.Frames.Count} duration={durationSeconds:0.00}s duration_ms={durationMs:0} size={size} fps={result.Request.Fps} scale={result.Request.ScalePercent} stop_reason={result.StopReason} renamed={renamed} trigger={result.Request.Trigger} window=\"{result.Request.WindowTitle}\" app=\"{result.Request.AppName}\"");

            RecordGifHistory(gifBytes, firstFramePng, timeline.Width, timeline.Height);

            bool clipboardOk = false;
            string? clipboardError = null;
            try
            {
                ClipboardWriter.CopyGif(path, firstFrameImage);
                clipboardOk = true;
                AppLog.Info($"gif clipboard=ok files=1 image=first-frame path=\"{path}\"");
            }
            catch (Exception clipboardEx)
            {
                clipboardError = clipboardEx.Message;
                AppLog.Error("gif clipboard failed", clipboardEx);
            }

            string autoStop = result.StopReason switch
            {
                "max-duration" => Loc.T("已达到最长录制时长，已自动停止并保存。"),
                "frame-limit" => Loc.T("已达到帧数上限（300 帧），已自动停止并保存。"),
                "memory-limit" => Loc.T("已达到内存上限（约 300MB），已自动停止并保存。"),
                _ => string.Empty,
            };
            if (clipboardOk)
            {
                string summary = Loc.F($"动图已保存并复制：{path}（{durationText} · {GifRecordingRules.FormatBytes(size)}）");
                string message = string.IsNullOrEmpty(autoStop) ? summary : autoStop + "\n" + summary;
                _tray?.ShowBalloon(AppBrand.Name, message, warning: false);
            }
            else
            {
                string message = Loc.F($"动图已保存，但复制到剪贴板失败：{path}（{clipboardError}）");
                if (!string.IsNullOrEmpty(autoStop))
                {
                    message = autoStop + "\n" + message;
                }

                _tray?.ShowBalloon(Loc.T("动图已保存"), message, warning: true);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("gif encode/save failed", ex);
            _tray?.ShowBalloon(Loc.T("GIF 录屏失败"), Loc.T("GIF 保存失败：") + ex.Message, warning: true);
        }
    }

    private void RecordGifHistory(byte[] gifBytes, byte[] firstFramePng, int width, int height)
    {
        if (!_settings.HistoryEnabled)
        {
            AppLog.Info("event=history-skipped reason=disabled source=gif context=gif");
            return;
        }

        try
        {
            _historyStore ??= new ScreenshotHistoryStore(GetHistoryDirectoryPath());
            HistoryAddResult result = _historyStore.AddGif(firstFramePng, gifBytes, HistorySource.Gif, DateTimeOffset.Now, enabled: true);
            if (result.Added && result.Entry is not null)
            {
                AppLog.Info($"event=history-added id={result.Entry.Id} source=gif width={result.Entry.Width} height={result.Entry.Height} context=gif gif_file={result.Entry.GifFileName}");
                _historyWindow?.Reload();
            }
            else
            {
                AppLog.Info($"event=history-add-failed source=gif context=gif disabled={result.Disabled} error=\"{result.Error}\"");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("gif history add failed", ex);
        }
    }

    /// <summary>
    /// 捕获入口（v0.14）：热键/托盘触发后先检查延时截图设置；延时 &gt; 0 时显示不抢焦点的倒计时胶囊，
    /// 倒计时结束才冻结画面，Esc/右键取消不截图。
    /// </summary>
    private void BeginCaptureRequest(CaptureKind kind, string trigger, long? startTimestamp)
    {
        if (_exiting)
        {
            return;
        }

        if (_countdown is not null)
        {
            AppLog.Info($"event=capture-ignored trigger={trigger} reason=countdown-active");
            return;
        }

        if (_session is not null)
        {
            AppLog.Info($"event=capture-ignored trigger={trigger} reason=session-active");
            return;
        }

        if (_fullscreenCaptureBusy)
        {
            AppLog.Info($"event=capture-ignored trigger={trigger} reason=fullscreen-busy");
            return;
        }

        int delay = _settings.CaptureDelaySeconds;
        if (delay <= 0)
        {
            StartCaptureRequest(kind, trigger, startTimestamp ?? Stopwatch.GetTimestamp());
            return;
        }

        MonitorInfo monitor;
        try
        {
            PixelPoint cursor = GetCursorGlobalPoint();
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            var layout = new MonitorLayout(monitors);
            int index = Math.Clamp(layout.FindMonitorIndex(cursor), 0, monitors.Count - 1);
            monitor = monitors[index];
        }
        catch (Exception ex)
        {
            AppLog.Error("countdown monitor resolve failed", ex);
            StartCaptureRequest(kind, trigger, Stopwatch.GetTimestamp());
            return;
        }

        CaptureCountdownWindow? countdown = null;
        countdown = new CaptureCountdownWindow(
            delay,
            monitor,
            onFinished: _ =>
            {
                if (!ReferenceEquals(_countdown, countdown))
                {
                    return;
                }

                _countdown = null;
                AppLog.Info($"event=countdown-finished kind={kind} trigger={trigger} delay={delay}");
                // 倒计时窗口已关闭并 DwmFlush；再让消息队列空闲一轮，确保浮层完全从屏幕消失再冻结画面。
                Dispatcher.BeginInvoke(
                    new Action(() => StartCaptureRequest(kind, trigger, Stopwatch.GetTimestamp())),
                    DispatcherPriority.ApplicationIdle);
            },
            onCanceled: reason =>
            {
                if (!ReferenceEquals(_countdown, countdown))
                {
                    return;
                }

                _countdown = null;
                AppLog.Info($"event=countdown-canceled kind={kind} trigger={trigger} delay={delay} reason={reason}");
            });
        _countdown = countdown;
        AppLog.Info($"event=countdown-begin kind={kind} trigger={trigger} delay={delay} monitor={monitor.DeviceName}");
        try
        {
            countdown.Start();
        }
        catch (Exception ex)
        {
            _countdown = null;
            AppLog.Error("countdown start failed", ex);
            countdown.Cancel("start-failed");
            _tray?.ShowBalloon(AppBrand.Name, Loc.T("无法显示延时倒计时，已取消本次截图。"), warning: true);
        }
    }

    private void StartCaptureRequest(CaptureKind kind, string trigger, long startTimestamp)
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

        if (_fullscreenCaptureBusy)
        {
            AppLog.Info($"event=capture-ignored trigger={trigger} reason=fullscreen-busy");
            return;
        }

        if (kind == CaptureKind.Fullscreen)
        {
            CaptureFullscreenNow(trigger, startTimestamp);
            return;
        }

        if (kind == CaptureKind.FixedRegion)
        {
            CaptureFixedRegionNow(trigger, startTimestamp);
            return;
        }

        if (kind is CaptureKind.QuickSave or CaptureKind.QuickPin or CaptureKind.QuickOcr)
        {
            CaptureQuickNow(kind, trigger, startTimestamp);
            return;
        }

        StartRegionCapture(trigger, startTimestamp);
    }

    private void StartRegionCapture(string trigger, long startTimestamp)
    {
        CaptureSession? session = null;

        try
        {
            AppLog.Info($"event=capture-start trigger={trigger} delay={_settings.CaptureDelaySeconds} includeCursor={_settings.IncludeCursor} hidePins={_settings.HidePinsOnCapture}");
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            MonitorEnumerator.LogMonitors(monitors);
            var layout = new MonitorLayout(monitors);

            // v0.14：开启“截图时隐藏贴图”时，在冻结前临时隐藏所有贴图（不进入冻结画面），会话结束后恢复。
            HidePinsIfEnabled("capture");

            List<FrozenFrame> frames = ScreenCapturer.CaptureAll(monitors, _settings.IncludeCursor);
            if (frames.Any(f => !f.Captured))
            {
                AppLog.Error("部分显示器截屏失败，已使用黑色占位。");
            }

            AppLog.Info($"latency captured_ms={ElapsedMs(startTimestamp):0.0}");

            CaptureOptions options = CaptureOptions.FromSettings(_settings, OnOverlayCustomColorChanged);
            session = new CaptureSession(
                layout,
                frames,
                options,
                startTimestamp,
                OnSessionCompleted,
                OnSessionCanceled,
                message => _tray?.ShowBalloon(AppBrand.Name, message, warning: true),
                message => _tray?.ShowBalloon(AppBrand.Name, message, warning: false));

            _session = session;
            session.Show();
            AppLog.Info($"latency shown_ms={ElapsedMs(startTimestamp):0.0} windows={layout.Count} options(magnifier={options.MagnifierEnabled},snap={options.SnapEnabled},threshold={options.SnapThresholdPx},saveDir={(options.SaveDirectory is null ? "<default>" : options.SaveDirectory)},toolbarLabels={options.ToolbarLabels},includeCursor={options.IncludeCursor},hidePins={options.HidePinsOnCapture},uiFont=\"{UiFontService.Current.EffectiveSource}\" fallback={UiFontService.Current.IsFallback})");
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

            RestorePinsIfHidden("capture-failed");
            _tray?.ShowBalloon(Loc.T("截图失败"), Loc.T("无法启动截图：") + ex.Message, warning: true);
        }
    }

    /// <summary>
    /// v0.14 全屏截图热键：立即捕获光标所在显示器整屏（含按设置的指针/隐藏贴图），不打开覆盖层，
    /// 直接复制到剪贴板并记录 fullscreen-copy WxH 日志 + 轻提示。
    /// </summary>
    private void CaptureFullscreenNow(string trigger, long startTimestamp)
    {
        if (_exiting || _session is not null || _fullscreenCaptureBusy)
        {
            return;
        }

        _fullscreenCaptureBusy = true;
        try
        {
            PixelPoint cursor = GetCursorGlobalPoint();
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            var layout = new MonitorLayout(monitors);
            int index = Math.Clamp(layout.FindMonitorIndex(cursor), 0, monitors.Count - 1);
            MonitorInfo target = monitors[index];
            (string windowTitle, string appName) = ResolveWindowIdentityAtPoint(cursor);
            AppLog.Info($"event=fullscreen-capture-start trigger={trigger} monitor={target.DeviceName} bounds=({target.Bounds.X},{target.Bounds.Y},{target.Bounds.Width},{target.Bounds.Height}) includeCursor={_settings.IncludeCursor} hidePins={_settings.HidePinsOnCapture}");

            HidePinsIfEnabled("fullscreen");
            List<FrozenFrame> frames = ScreenCapturer.CaptureAll(new[] { target }, _settings.IncludeCursor);
            RestorePinsIfHidden("fullscreen-captured");

            FrozenFrame frame = frames[0];
            BitmapSource image = ApplyWatermark(frame.Original, "fullscreen");
            ClipboardWriter.Copy(image);

            AppLog.Info($"event=fullscreen-copy {image.PixelWidth}x{image.PixelHeight} monitor={target.DeviceName} trigger={trigger} captured={frame.Captured} elapsed_ms={ElapsedMs(startTimestamp):0.0}");
            AppLog.Info($"fullscreen-copy {image.PixelWidth}x{image.PixelHeight}");
            RecordHistory(image, HistorySource.Fullscreen, "fullscreen");
            _tray?.ShowBalloon(AppBrand.Name, Loc.F($"全屏截图已复制到剪贴板（{image.PixelWidth}×{image.PixelHeight}）"), warning: false);
            TryAutoSaveAfterCopy(image, CaptureFileType.Screenshot, "fullscreen", windowTitle, appName);
            NotifyPostActions(image, CaptureFileType.Screenshot, savedPath: null, ActionEventKind.Copy, "fullscreen");
        }
        catch (Exception ex)
        {
            AppLog.Error("fullscreen capture failed", ex);
            _tray?.ShowBalloon(Loc.T("全屏截图失败"), Loc.T("无法完成全屏截图：") + ex.Message, warning: true);
        }
        finally
        {
            RestorePinsIfHidden("fullscreen-finally");
            _fullscreenCaptureBusy = false;
        }
    }

    /// <summary>v0.16：按当前设置给输出位图叠加文字水印（未启用或文字为空时原样返回）；异常时回退原图并记录日志。</summary>
    private BitmapSource ApplyWatermark(BitmapSource image, string context)
    {
        WatermarkOptions? options = WatermarkOptions.FromSettings(_settings);
        if (options is null)
        {
            return image;
        }

        try
        {
            BitmapSource result = WatermarkRenderer.Apply(image, options);
            AppLog.Info($"watermark applied context={context} position={WatermarkLayout.ToSettingsValue(options.Position)} opacity={WatermarkLayout.ToSettingsValue(options.Opacity)} text=\"{options.Text}\" output={result.PixelWidth}x{result.PixelHeight}");
            return result;
        }
        catch (Exception ex)
        {
            AppLog.Error($"watermark apply failed context={context}", ex);
            return image;
        }
    }

    /// <summary>
    /// v0.16 固定区域热键：已设置且完整位于某显示器内 → 直接捕获该区域（含延时/指针/隐藏贴图/水印/历史/自动保存），
    /// 复制到剪贴板并气泡提示，不打开覆盖层；未设置 → 提示；越界（分辨率变化）→ 提示并回退到普通区域截图重新框选。
    /// </summary>
    private void CaptureFixedRegionNow(string trigger, long startTimestamp)
    {
        if (_exiting || _session is not null || _fullscreenCaptureBusy)
        {
            return;
        }

        PixelRect? configured = _settings.FixedRegion;
        if (configured is not PixelRect region)
        {
            AppLog.Info($"fixed-region-not-configured trigger={trigger}");
            _tray?.ShowBalloon(AppBrand.Name, Loc.T("尚未设置固定区域，请在 设置 → 截图与热键 中框选"), warning: true);
            return;
        }

        List<MonitorInfo> monitors;
        MonitorInfo? target = null;
        try
        {
            monitors = MonitorEnumerator.Enumerate();
            PixelRect? containing = FixedRegionRules.FindContainingMonitor(region, monitors.Select(m => m.Bounds));
            if (containing is PixelRect bounds)
            {
                target = monitors.First(m => m.Bounds == bounds);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("fixed-region monitor resolve failed", ex);
        }

        if (target is null)
        {
            AppLog.Info($"fixed-region-out-of-bounds region=({region.X},{region.Y},{region.Width},{region.Height}) trigger={trigger} fallback=region-capture");
            _tray?.ShowBalloon(AppBrand.Name, Loc.T("固定区域已超出当前显示器范围（可能分辨率/显示器布局已变化），请重新框选固定区域。"), warning: true);
            StartRegionCapture(trigger + "-fallback", startTimestamp);
            return;
        }

        _fullscreenCaptureBusy = true;
        try
        {
            (string windowTitle, string appName) = ResolveWindowIdentityAtPoint(new PixelPoint(region.X + (region.Width / 2), region.Y + (region.Height / 2)));
            AppLog.Info($"event=fixed-region-capture-start trigger={trigger} region=({region.X},{region.Y},{region.Width},{region.Height}) monitor={target.DeviceName} includeCursor={_settings.IncludeCursor} hidePins={_settings.HidePinsOnCapture}");
            HidePinsIfEnabled("fixed-region");
            List<FrozenFrame> frames = ScreenCapturer.CaptureAll(new[] { target }, _settings.IncludeCursor);
            RestorePinsIfHidden("fixed-region-captured");

            FrozenFrame frame = frames[0];
            int localX = region.X - target.Bounds.X;
            int localY = region.Y - target.Bounds.Y;
            if (localX < 0 || localY < 0 || localX + region.Width > frame.Width || localY + region.Height > frame.Height)
            {
                AppLog.Info($"fixed-region-out-of-frame region=({region.X},{region.Y},{region.Width},{region.Height}) frame=({frame.Width}x{frame.Height})");
                _tray?.ShowBalloon(AppBrand.Name, Loc.T("固定区域已超出当前显示器范围，请重新框选固定区域。"), warning: true);
                return;
            }

            var cropped = new CroppedBitmap(frame.Original, new System.Windows.Int32Rect(localX, localY, region.Width, region.Height));
            cropped.Freeze();
            BitmapSource image = ApplyWatermark(cropped, "fixed-region");
            ClipboardWriter.Copy(image);

            AppLog.Info($"event=fixed-region-copy {image.PixelWidth}x{image.PixelHeight} region=({region.X},{region.Y},{region.Width},{region.Height}) monitor={target.DeviceName} trigger={trigger} captured={frame.Captured} elapsed_ms={ElapsedMs(startTimestamp):0.0}");
            AppLog.Info($"fixed-region-copy {image.PixelWidth}x{image.PixelHeight}");
            RecordHistory(image, HistorySource.Screenshot, "fixed-region");
            _tray?.ShowBalloon(AppBrand.Name, Loc.F($"固定区域截图已复制到剪贴板（{image.PixelWidth}×{image.PixelHeight}）"), warning: false);
            TryAutoSaveAfterCopy(image, CaptureFileType.Screenshot, "fixed-region", windowTitle, appName);
            NotifyPostActions(image, CaptureFileType.Screenshot, savedPath: null, ActionEventKind.Copy, "fixed-region");
        }
        catch (Exception ex)
        {
            AppLog.Error("fixed-region capture failed", ex);
            _tray?.ShowBalloon(Loc.T("固定区域截图失败"), Loc.T("无法完成固定区域截图：") + ex.Message, warning: true);
        }
        finally
        {
            RestorePinsIfHidden("fixed-region-finally");
            _fullscreenCaptureBusy = false;
        }
    }

    private static PixelPoint GetCursorGlobalPoint() =>
        NativeMethods.GetCursorPos(out NativeMethods.POINT pt) ? new PixelPoint(pt.X, pt.Y) : new PixelPoint(0, 0);

    /// <summary>v0.18：解析指定屏幕坐标处窗口的标题与进程名（{window}/{app}；桌面/Shell/取不到为空串）。</summary>
    private static (string Title, string App) ResolveWindowIdentityAtPoint(PixelPoint point)
    {
        uint ownProcessId = (uint)Environment.ProcessId;
        try
        {
            WindowTarget? target = WindowProbe.FindWindowAt(point, ownProcessId);
            if (target is WindowTarget hit)
            {
                return WindowProbe.GetWindowIdentity(hit.Handle);
            }

            IntPtr foreground = NativeMethods.GetForegroundWindow();
            if (foreground != IntPtr.Zero)
            {
                NativeMethods.GetWindowThreadProcessId(foreground, out uint pid);
                if (pid != 0 && pid != ownProcessId)
                {
                    return WindowProbe.GetWindowIdentity(foreground);
                }
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("resolve window identity failed", ex);
        }

        return (string.Empty, string.Empty);
    }

    /// <summary>
    /// v0.18 快捷动作热键（截图并保存 / 截图并贴图 / 截图并 OCR）：
    /// 按下后立即捕获光标所在显示器整屏（与全屏热键一致：遵循延时、包含光标、隐藏贴图、水印），不打开覆盖层。
    /// 截图并保存：按当前格式/质量/保存目录/模板直接保存（冲突追加 _2/_3，不弹对话框），记历史并按“保存时同时复制”复制；
    /// 截图并贴图：在原位置创建贴图，不记历史/不复制；截图并 OCR：对未加水印的原图运行 OCR 并打开结果面板（不记历史）。
    /// </summary>
    private void CaptureQuickNow(CaptureKind kind, string trigger, long startTimestamp)
    {
        if (_exiting || _session is not null || _fullscreenCaptureBusy)
        {
            return;
        }

        _fullscreenCaptureBusy = true;
        try
        {
            PixelPoint cursor = GetCursorGlobalPoint();
            List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
            var layout = new MonitorLayout(monitors);
            int index = Math.Clamp(layout.FindMonitorIndex(cursor), 0, monitors.Count - 1);
            MonitorInfo target = monitors[index];
            (string windowTitle, string appName) = ResolveWindowIdentityAtPoint(cursor);
            AppLog.Info($"event=quick-capture-start kind={kind} trigger={trigger} monitor={target.DeviceName} bounds=({target.Bounds.X},{target.Bounds.Y},{target.Bounds.Width},{target.Bounds.Height}) includeCursor={_settings.IncludeCursor} hidePins={_settings.HidePinsOnCapture}");

            HidePinsIfEnabled("quick");
            List<FrozenFrame> frames = ScreenCapturer.CaptureAll(new[] { target }, _settings.IncludeCursor);
            RestorePinsIfHidden("quick-captured");

            FrozenFrame frame = frames[0];
            if (kind == CaptureKind.QuickSave)
            {
                BitmapSource image = ApplyWatermark(frame.Original, "quick-save");
                SaveFormat format = Enum.IsDefined(_settings.SaveFormat) ? _settings.SaveFormat : SaveFormat.Png;
                ImageQuality quality = Enum.IsDefined(_settings.ImageQuality) ? _settings.ImageQuality : ImageQuality.Medium;
                string directory = CaptureNaming.ResolveSaveDirectory(_settings.SaveDirectory);
                Directory.CreateDirectory(directory);
                string fileName = CaptureNaming.FormatFileName(DateTime.Now, CaptureFileType.Screenshot, _settings.FileNameTemplate, CaptureNaming.NextSequence(), format, image.PixelWidth, image.PixelHeight, windowTitle, appName);
                string path = AutoActionPolicy.ResolveUniquePath(directory, fileName);
                ImageWriter.Save(image, path, format, quality);
                bool renamed = !string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase);
                AppLog.Info($"quick-save {image.PixelWidth}x{image.PixelHeight} path=\"{path}\" format={SaveFormats.ToSettingsValue(format)} quality={ImageQualities.ToSettingsValue(quality)} trigger={trigger} renamed={renamed} window=\"{windowTitle}\" app=\"{appName}\" elapsed_ms={ElapsedMs(startTimestamp):0.0}");
                AppLog.Info($"event=quick-save trigger={trigger} output={image.PixelWidth}x{image.PixelHeight} path=\"{path}\"");
                RecordHistory(image, HistorySource.Screenshot, "quick-save");
                TryCopyAfterSave(image, "quick-save");
                NotifyPostActions(image, CaptureFileType.Screenshot, path, ActionEventKind.Save, "quick-save");
                _tray?.ShowBalloon(AppBrand.Name, Loc.F($"截图已保存（{image.PixelWidth}×{image.PixelHeight}）：{path}"), warning: false);
            }
            else if (kind == CaptureKind.QuickPin)
            {
                BitmapSource image = ApplyWatermark(frame.Original, "quick-pin");
                PinManager pinManager = EnsurePinManager();
                PixelRect origin = target.Bounds;
                pinManager.ShowPin(image, origin);
                AppLog.Info($"quick-pin {image.PixelWidth}x{image.PixelHeight} trigger={trigger} bounds=({origin.X},{origin.Y},{origin.Width},{origin.Height}) window=\"{windowTitle}\" app=\"{appName}\" elapsed_ms={ElapsedMs(startTimestamp):0.0}");
                _tray?.ShowBalloon(AppBrand.Name, Loc.F($"截图已贴图（{image.PixelWidth}×{image.PixelHeight}）"), warning: false);
            }
            else
            {
                // 与覆盖层 OCR 一致：使用未叠加水印的捕获原图识别（避免水印干扰文字识别）；不写历史/剪贴板/自动保存。
                BitmapSource raw = frame.Original;
                AppLog.Info($"quick-ocr {raw.PixelWidth}x{raw.PixelHeight} trigger={trigger} language={OcrLanguageModes.ToSettingsValue(_settings.OcrLanguage)} window=\"{windowTitle}\" app=\"{appName}\" elapsed_ms={ElapsedMs(startTimestamp):0.0}");
                var window = new OcrResultWindow(raw, _settings.OcrLanguage);
                window.ShowDialog();
            }
        }
        catch (Exception ex)
        {
            string failTitle = kind switch
            {
                CaptureKind.QuickSave => Loc.T("截图并保存失败"),
                CaptureKind.QuickPin => Loc.T("截图并贴图失败"),
                _ => Loc.T("截图并 OCR 失败"),
            };
            AppLog.Error($"quick capture failed kind={kind} trigger={trigger}", ex);
            _tray?.ShowBalloon(failTitle, Loc.T("快捷动作执行失败：") + ex.Message, warning: true);
        }
        finally
        {
            RestorePinsIfHidden("quick-finally");
            _fullscreenCaptureBusy = false;
        }
    }

    private void HidePinsIfEnabled(string reason)
    {
        if (!_settings.HidePinsOnCapture || _pinsHiddenForCapture)
        {
            return;
        }

        try
        {
            PinManager pinManager = EnsurePinManager();
            int hidden = pinManager.HideAllForCapture();
            _pinsHiddenForCapture = true;
            AppLog.Info($"event=pins-hidden-for-capture reason={reason} hidden={hidden} total={pinManager.Count}");
            if (hidden > 0)
            {
                // 等待桌面合成刷新，确保隐藏后的贴图不残留在冻结画面中。
                NativeMethods.DwmFlush();
                Thread.Sleep(45);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("hide pins for capture failed", ex);
        }
    }

    private void RestorePinsIfHidden(string reason)
    {
        if (!_pinsHiddenForCapture)
        {
            return;
        }

        _pinsHiddenForCapture = false;
        try
        {
            int restored = _pinManager?.RestoreAfterCapture() ?? 0;
            AppLog.Info($"event=pins-restored reason={reason} restored={restored}");
            if (restored > 0)
            {
                NativeMethods.DwmFlush();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("restore pins after capture failed", ex);
        }
    }

    // ------------------------------------------------------------------ 设置窗口与立即应用

    private void OpenSettingsWindow()
    {
        if (_exiting)
        {
            return;
        }

        if (_gifRecorder is { IsActive: true })
        {
            AppLog.Info("settings-window ignored reason=gif-recording-active");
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
        // v0.24：runtimeInitial 保持运行时真实热键，current 为界面草稿（语言即时预览重开时保留未保存编辑）。
        AppSettings runtimeInitial = _settings with
        {
            Hotkey = _hotkey.ToDisplayString(),
            FullscreenHotkey = _fullscreenHotkey?.ToDisplayString() ?? string.Empty,
            FixedRegionHotkey = _fixedRegionHotkey?.ToDisplayString() ?? string.Empty,
            CaptureSaveHotkey = _captureSaveHotkey?.ToDisplayString() ?? string.Empty,
            CapturePinHotkey = _capturePinHotkey?.ToDisplayString() ?? string.Empty,
            CaptureOcrHotkey = _captureOcrHotkey?.ToDisplayString() ?? string.Empty,
            GifHotkey = _gifHotkey?.ToDisplayString() ?? string.Empty,
        };
        bool autostartActual = AutostartManager.IsEnabled();
        AppSettings current = runtimeInitial;
        SettingsWindowRestartState? restart = null;
        bool previewInvoked = false;
        Action<CoreThemeMode> previewTheme = mode =>
        {
            previewInvoked = true;
            PreviewSettingsTheme(mode);
        };
        Action<string> previewFont = font =>
        {
            previewInvoked = true;
            PreviewSettingsFont(font);
        };

        try
        {
            while (true)
            {
                var window = new SettingsWindow(
                    current,
                    autostartActual,
                    _hotkeyRegistered,
                    _fullscreenHotkeyRegistered,
                    _fixedRegionHotkeyRegistered,
                    _captureSaveHotkeyRegistered,
                    _capturePinHotkeyRegistered,
                    _captureOcrHotkeyRegistered,
                    PickFixedRegionForSettings,
                    ApplySettingsFromWindow,
                    gifHotkeyRegistered: _gifHotkeyRegistered,
                    checkUpdateNow: CheckForUpdatesFromSettingsAsync,
                    previewTheme: previewTheme,
                    previewFont: previewFont,
                    runtimeInitial: runtimeInitial,
                    restart: restart);
                _settingsWindow = window;
                _lastSettingsApplyResult = null;
                if (restart is null)
                {
                    AppLog.Info($"settings-window open hotkey={current.Hotkey} registered={_hotkeyRegistered} fullscreenHotkey={(current.FullscreenHotkey.Length == 0 ? "<disabled>" : current.FullscreenHotkey)} fullscreenRegistered={_fullscreenHotkeyRegistered} fixedRegionHotkey={(current.FixedRegionHotkey.Length == 0 ? "<disabled>" : current.FixedRegionHotkey)} fixedRegionRegistered={_fixedRegionHotkeyRegistered} quickSaveHotkey={(current.CaptureSaveHotkey.Length == 0 ? "<disabled>" : current.CaptureSaveHotkey)} quickSaveRegistered={_captureSaveHotkeyRegistered} quickPinHotkey={(current.CapturePinHotkey.Length == 0 ? "<disabled>" : current.CapturePinHotkey)} quickPinRegistered={_capturePinHotkeyRegistered} quickOcrHotkey={(current.CaptureOcrHotkey.Length == 0 ? "<disabled>" : current.CaptureOcrHotkey)} quickOcrRegistered={_captureOcrHotkeyRegistered} gifHotkey={(current.GifHotkey.Length == 0 ? "<disabled>" : current.GifHotkey)} gifRegistered={_gifHotkeyRegistered} gifFps={current.GifFps} gifMaxSeconds={current.GifMaxSeconds} gifScale={current.GifScalePercent} delay={current.CaptureDelaySeconds} autostartRegistry={autostartActual}");
                }
                else
                {
                    AppLog.Info($"settings-window reopen language={UiLanguages.ToSettingsValue(Loc.Language)} page={restart.PageIndex}");
                }

                bool? saved = window.ShowDialog();
                AppLog.Info($"settings-window closed saved={saved == true} previewLanguage={(window.RequestedPreviewLanguage is UiLanguage requestedPreview ? UiLanguages.ToSettingsValue(requestedPreview) : "<none>")}");

                if (window.RequestedPreviewLanguage is UiLanguage previewLanguage && window.PendingRestartState is SettingsWindowRestartState restartState)
                {
                    // v0.24：语言即时预览——切换全局语言、刷新已打开窗口，并以草稿/页面/滚动/窗口位置重开设置窗口。
                    previewInvoked = true;
                    _settingsWindow = null;
                    Loc.SetLanguage(previewLanguage);
                    AppLog.Info($"settings preview ui-language={UiLanguages.ToSettingsValue(previewLanguage)}");
                    RefreshOpenWindowsForLanguagePreview(window);
                    current = restartState.Draft;
                    restart = restartState;
                    continue;
                }

                if (saved == true)
                {
                    SettingsApplyResult? result = _lastSettingsApplyResult;
                    if (!string.IsNullOrEmpty(result?.Warning))
                    {
                        _tray?.ShowBalloon(Loc.T("设置已保存"), result!.Warning!, warning: true);
                    }
                    else
                    {
                        _tray?.ShowBalloon(AppBrand.Name, Loc.T("设置已保存并立即生效。"), warning: false);
                    }
                }
                else
                {
                    // 取消/关闭窗口：若本次会话做过主题/字体/语言即时预览，恢复已保存设置且不写盘。
                    RevertSettingsPreview(previewInvoked);
                }

                break;
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("settings window failed", ex);
            RevertSettingsPreview(previewInvoked);
            _tray?.ShowBalloon(Loc.T("设置"), Loc.T("打开设置窗口失败：") + ex.Message, warning: true);
        }
        finally
        {
            _settingsWindow = null;
        }
    }

    /// <summary>v0.24：设置页切换外观主题时立即预览（不写 settings.json）；取消/关闭由 RevertSettingsPreview 还原。</summary>
    private void PreviewSettingsTheme(CoreThemeMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            return;
        }

        CoreThemeMode previous = _themeMode;
        ApplyThemeForMode(mode, "preview");
        AppLog.Info($"settings preview theme-mode={CoreThemeModes.ToSettingsValue(mode)} effective={(_effectiveDark ? "dark" : "light")} previous={CoreThemeModes.ToSettingsValue(previous)}");
    }

    /// <summary>v0.24：设置页输入/选择界面字体时立即预览（不写 settings.json）；取消/关闭由 RevertSettingsPreview 还原。</summary>
    private void PreviewSettingsFont(string? requestedFont)
    {
        UiFontResolution resolution = UiFontService.Apply(requestedFont, log: false);
        AppLog.Info($"settings preview ui-font=\"{resolution.Requested}\" effective=\"{resolution.EffectiveSource}\" display=\"{resolution.EffectiveDisplayName}\" fallback={resolution.IsFallback}");
    }

    /// <summary>v0.24：取消/关闭设置窗口后，把预览过的主题/字体/语言彻底还原为已保存设置（不写盘）。</summary>
    private void RevertSettingsPreview(bool previewInvoked)
    {
        UiLanguage persistedLanguage = Enum.IsDefined(_settings.UiLanguage) ? _settings.UiLanguage : UiLanguage.ZhCn;
        CoreThemeMode persistedTheme = Enum.IsDefined(_settings.ThemeMode) ? _settings.ThemeMode : CoreThemeMode.Light;
        UiFontResolution persistedFont = UiFontCatalog.Resolve(_settings.UiFont);
        bool languageChanged = Loc.Language != persistedLanguage;
        bool themeChanged = _themeMode != persistedTheme || _effectiveDark != ResolveEffectiveDark(persistedTheme);
        bool fontChanged = !string.Equals(AppTheme.FontSource, persistedFont.EffectiveSource, StringComparison.OrdinalIgnoreCase);

        if (languageChanged)
        {
            Loc.SetLanguage(persistedLanguage);
        }

        if (themeChanged)
        {
            ApplyThemeForMode(persistedTheme, "preview-reverted", forceLog: true);
        }

        if (fontChanged)
        {
            UiFontService.Apply(_settings.UiFont, log: false);
        }

        if (languageChanged)
        {
            RefreshOpenWindowsForLanguagePreview(null);
        }

        if (previewInvoked || languageChanged || themeChanged || fontChanged)
        {
            AppLog.Info($"settings preview-reverted ui-language={UiLanguages.ToSettingsValue(persistedLanguage)} theme-mode={CoreThemeModes.ToSettingsValue(persistedTheme)} ui-font=\"{persistedFont.Requested}\" effective=\"{persistedFont.EffectiveSource}\" changed={(languageChanged || themeChanged || fontChanged ? "true" : "false")}");
        }
    }

    /// <summary>v0.24：界面语言即时预览/还原时刷新其它已打开窗口（历史窗口重开保持选中/位置；OCR/二维码/贴图原地刷新文案）。</summary>
    private void RefreshOpenWindowsForLanguagePreview(SettingsWindow? exclude)
    {
        ReplaceHistoryWindowForLanguagePreview();
        foreach (Window open in Win11Window.GetOpenWindows())
        {
            if (ReferenceEquals(open, exclude) || open is HistoryWindow or SettingsWindow)
            {
                continue;
            }

            try
            {
                switch (open)
                {
                    case OcrResultWindow ocr:
                        ocr.RefreshLanguage();
                        break;
                    case QrResultWindow qr:
                        qr.RefreshLanguage();
                        break;
                    case PinWindow pin:
                        pin.RefreshLanguage();
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("refresh open window language failed", ex);
            }
        }
    }

    /// <summary>历史窗口文案在构造时固化：语言切换时按当前选中条目与窗口位置重开一个新窗口。</summary>
    private void ReplaceHistoryWindowForLanguagePreview()
    {
        HistoryWindow? old = _historyWindow;
        if (old is null)
        {
            return;
        }

        try
        {
            _historyStore ??= new ScreenshotHistoryStore(GetHistoryDirectoryPath());
            WindowState state = old.WindowState;
            bool wasVisible = old.IsVisible;
            var window = new HistoryWindow(
                _historyStore,
                OnHistoryPinRequested,
                () => _settings.SaveDirectory,
                () => _settings.FileNameTemplate,
                OnHistoryUploadRequested,
                initialSelectionId: old.SelectedId)
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = old.Left,
                Top = old.Top,
                ShowActivated = false,
            };
            _historyWindow = window;
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(_historyWindow, window))
                {
                    _historyWindow = null;
                }

                AppLog.Info("history-window closed");
            };
            old.Close();
            if (wasVisible)
            {
                window.Show();
                if (state == WindowState.Maximized)
                {
                    window.WindowState = WindowState.Maximized;
                }
                else if (state == WindowState.Minimized)
                {
                    window.WindowState = WindowState.Minimized;
                }
            }

            AppLog.Info("history-window language-refreshed");
        }
        catch (Exception ex)
        {
            AppLog.Error("history window language refresh failed", ex);
        }
    }

    /// <summary>v0.16：设置页「框选固定区域…」打开冻结覆盖层（拖拽/点击窗口/方向键，Enter 确认返回区域，Esc 取消）。</summary>
    private PixelRect? PickFixedRegionForSettings()
    {
        if (_exiting || _session is not null)
        {
            AppLog.Info("fixed-region-pick ignored reason=busy");
            return null;
        }

        try
        {
            AppLog.Info("fixed-region-pick start");
            PixelRect? picked = FixedRegionPicker.Pick();
            AppLog.Info(picked is PixelRect region
                ? $"fixed-region-pick done region=({region.X},{region.Y},{region.Width},{region.Height})"
                : "fixed-region-pick canceled");
            return picked;
        }
        catch (Exception ex)
        {
            AppLog.Error("fixed-region-pick failed", ex);
            _tray?.ShowBalloon(AppBrand.Name, Loc.T("框选固定区域失败：") + ex.Message, warning: true);
            return null;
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
            return SettingsApplyResult.Fail(Loc.T("应用尚未完成初始化，无法保存设置。"));
        }

        if (!HotkeyGesture.TryParse(requested.Hotkey, out HotkeyGesture newGesture, out string hotkeyError))
        {
            return SettingsApplyResult.Fail(Loc.F($"热键无效：{hotkeyError} 未保存任何更改，原热键保持不变。"));
        }

        HotkeyGesture? newFullscreenGesture = null;
        if (!string.IsNullOrWhiteSpace(requested.FullscreenHotkey))
        {
            if (!HotkeyGesture.TryParse(requested.FullscreenHotkey, out HotkeyGesture parsedFullscreen, out string fullscreenError))
            {
                return SettingsApplyResult.Fail(Loc.F($"全屏截图热键无效：{fullscreenError} 未保存任何更改，原热键保持不变。"));
            }

            newFullscreenGesture = parsedFullscreen;
        }

        HotkeyGesture? newFixedRegionGesture = null;
        if (!string.IsNullOrWhiteSpace(requested.FixedRegionHotkey))
        {
            if (!HotkeyGesture.TryParse(requested.FixedRegionHotkey, out HotkeyGesture parsedFixedRegion, out string fixedRegionError))
            {
                return SettingsApplyResult.Fail(Loc.F($"固定区域截图热键无效：{fixedRegionError} 未保存任何更改，原热键保持不变。"));
            }

            newFixedRegionGesture = parsedFixedRegion;
        }

        HotkeyGesture? newQuickSaveGesture = null;
        if (!string.IsNullOrWhiteSpace(requested.CaptureSaveHotkey))
        {
            if (!HotkeyGesture.TryParse(requested.CaptureSaveHotkey, out HotkeyGesture parsedQuickSave, out string quickSaveError))
            {
                return SettingsApplyResult.Fail(Loc.F($"截图并保存热键无效：{quickSaveError} 未保存任何更改，原热键保持不变。"));
            }

            newQuickSaveGesture = parsedQuickSave;
        }

        HotkeyGesture? newQuickPinGesture = null;
        if (!string.IsNullOrWhiteSpace(requested.CapturePinHotkey))
        {
            if (!HotkeyGesture.TryParse(requested.CapturePinHotkey, out HotkeyGesture parsedQuickPin, out string quickPinError))
            {
                return SettingsApplyResult.Fail(Loc.F($"截图并贴图热键无效：{quickPinError} 未保存任何更改，原热键保持不变。"));
            }

            newQuickPinGesture = parsedQuickPin;
        }

        HotkeyGesture? newQuickOcrGesture = null;
        if (!string.IsNullOrWhiteSpace(requested.CaptureOcrHotkey))
        {
            if (!HotkeyGesture.TryParse(requested.CaptureOcrHotkey, out HotkeyGesture parsedQuickOcr, out string quickOcrError))
            {
                return SettingsApplyResult.Fail(Loc.F($"截图并 OCR 热键无效：{quickOcrError} 未保存任何更改，原热键保持不变。"));
            }

            newQuickOcrGesture = parsedQuickOcr;
        }

        HotkeyGesture? newGifGesture = null;
        if (!string.IsNullOrWhiteSpace(requested.GifHotkey))
        {
            if (!HotkeyGesture.TryParse(requested.GifHotkey, out HotkeyGesture parsedGif, out string gifError))
            {
                return SettingsApplyResult.Fail(Loc.F($"GIF 录屏热键无效：{gifError} 未保存任何更改，原热键保持不变。"));
            }

            newGifGesture = parsedGif;
        }

        string? hotkeyConflict = HotkeySetRules.FindConflict(
            newGesture,
            newFullscreenGesture,
            newFixedRegionGesture,
            newQuickSaveGesture,
            newQuickPinGesture,
            newQuickOcrGesture,
            newGifGesture);
        if (hotkeyConflict is not null)
        {
            return SettingsApplyResult.Fail(hotkeyConflict + Loc.T("未保存任何更改。"));
        }

        if (!AppSettings.IsValidCaptureDelay(requested.CaptureDelaySeconds))
        {
            return SettingsApplyResult.Fail(Loc.T("延时截图仅支持 0（无延时）/ 3 / 5 / 10 秒。未保存任何更改。"));
        }

        if (requested.SnapThresholdPx < AppSettings.MinSnapThresholdPx || requested.SnapThresholdPx > AppSettings.MaxSnapThresholdPx)
        {
            return SettingsApplyResult.Fail(Loc.F($"吸附阈值需为 {AppSettings.MinSnapThresholdPx}–{AppSettings.MaxSnapThresholdPx} 的整数（物理像素）。"));
        }

        if (!CaptureNaming.TryNormalizeFileNameTemplate(requested.FileNameTemplate, out string normalizedFileNameTemplate, out string? fileNameTemplateError))
        {
            return SettingsApplyResult.Fail(Loc.F($"文件名模板无效：{fileNameTemplateError} 未保存任何更改（可点击“恢复默认”）。"));
        }

        if (!CustomCommandRules.TryNormalizeCommand(requested.CustomCommand, out string normalizedCustomCommand, out string? customCommandError))
        {
            return SettingsApplyResult.Fail(Loc.F($"自定义命令无效：{customCommandError} 未保存任何更改。"));
        }

        if (requested.CustomCommandEnabled && normalizedCustomCommand.Length == 0)
        {
            return SettingsApplyResult.Fail(Loc.T("已启用自定义命令但命令为空，请填写命令或关闭开关。未保存任何更改。"));
        }

        if (!ImageHostRules.TryNormalizeUrl(requested.ImageHostUrl, out string normalizedImageHostUrl, out string? imageHostUrlError))
        {
            return SettingsApplyResult.Fail(Loc.F($"图床上传地址无效：{imageHostUrlError} 未保存任何更改。"));
        }

        if (requested.ImageHostEnabled && normalizedImageHostUrl.Length == 0)
        {
            return SettingsApplyResult.Fail(Loc.T("已启用图床上传但上传地址为空，请填写 http/https 地址或关闭开关。未保存任何更改。"));
        }

        if (!ImageHostRules.TryNormalizeHeaders(requested.ImageHostHeaders, out string normalizedImageHostHeaders, out string? imageHostHeadersError))
        {
            return SettingsApplyResult.Fail(Loc.F($"图床请求头无效：{imageHostHeadersError} 未保存任何更改。"));
        }

        if (!ImageHostRules.TryNormalizeFieldName(requested.ImageHostField, out string normalizedImageHostField, out string? imageHostFieldError))
        {
            return SettingsApplyResult.Fail(Loc.F($"图床文件字段名无效：{imageHostFieldError} 未保存任何更改。"));
        }

        if (!ImageHostRules.TryNormalizeLinkPath(requested.ImageHostLinkPath, out string normalizedImageHostLinkPath, out string? imageHostLinkPathError))
        {
            return SettingsApplyResult.Fail(Loc.F($"图床响应链接字段无效：{imageHostLinkPathError} 未保存任何更改。"));
        }

        if (!UpdateFeedRules.TryNormalizeFeedUrl(requested.UpdateFeedUrl, out string normalizedUpdateFeedUrl, out string? updateFeedUrlError))
        {
            return SettingsApplyResult.Fail(Loc.F($"更新源地址无效：{updateFeedUrlError} 未保存任何更改。"));
        }

        if (!SettingsCodec.TryNormalizeUpdateSkippedVersion(requested.UpdateSkippedVersion, out string normalizedUpdateSkippedVersion))
        {
            return SettingsApplyResult.Fail(Loc.T("跳过版本无效，未保存任何更改。"));
        }

        if (!SettingsCodec.TryNormalizeLastUpdateCheck(requested.LastUpdateCheck, out string normalizedLastUpdateCheck))
        {
            return SettingsApplyResult.Fail(Loc.T("上次检查时间无效，未保存任何更改。"));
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
                return SettingsApplyResult.Fail(Loc.F($"保存目录不可用：{ex.Message} 未保存任何更改。"));
            }
        }

        bool oldAutoUpdateCheck = _settings.AutoUpdateCheck;
        HotkeySnapshot oldHotkeys = CaptureHotkeySnapshot();
        HotkeyGesture oldGesture = oldHotkeys.Primary;
        bool oldRegistered = oldHotkeys.PrimaryRegistered;
        HotkeyGesture? oldFullscreen = oldHotkeys.Fullscreen;
        bool oldFullscreenRegistered = oldHotkeys.FullscreenRegistered;
        HotkeyGesture? oldFixedRegion = oldHotkeys.FixedRegion;
        bool oldFixedRegionRegistered = oldHotkeys.FixedRegionRegistered;
        HotkeyGesture? oldQuickSave = oldHotkeys.QuickSave;
        bool oldQuickSaveRegistered = oldHotkeys.QuickSaveRegistered;
        HotkeyGesture? oldQuickPin = oldHotkeys.QuickPin;
        bool oldQuickPinRegistered = oldHotkeys.QuickPinRegistered;
        HotkeyGesture? oldQuickOcr = oldHotkeys.QuickOcr;
        bool oldQuickOcrRegistered = oldHotkeys.QuickOcrRegistered;
        HotkeyGesture? oldGif = oldHotkeys.Gif;
        bool oldGifRegistered = oldHotkeys.GifRegistered;
        bool hotkeyChanged = false;
        bool fullscreenChanged = false;
        bool fixedRegionChanged = false;
        bool quickSaveChanged = false;
        bool quickPinChanged = false;
        bool quickOcrChanged = false;
        bool gifChanged = false;
        string? warning = null;
        var skipRegister = new HashSet<HotkeySlot>();

        // v0.24：打开设置时即已占用/未注册成功的热键槽位，保存时自动留空禁用（主热键保留原值但不注册）并给出警告，
        // 不再阻塞其它设置保存；用户主动改成的可用热键仍走下方事务式注册并在失败时整体回滚。
        void AddAutoDisableWarning(string label, HotkeyGesture oldUnavailable)
        {
            warning = CombineWarnings(warning, Loc.F($"{label} {oldUnavailable.ToDisplayString()} 被其他程序占用，已禁用该热键，可在设置中重新设置。"));
        }

        bool HandleOptionalUnavailable(HotkeySlot slot, HotkeyGesture? oldOptional, bool oldOptionalRegistered, ref HotkeyGesture? requestedOptional)
        {
            if (oldOptional is not HotkeyGesture oldValue || oldOptionalRegistered)
            {
                return false;
            }

            string label = HotkeySetRules.GetSlotDisplayName(slot);
            if (requestedOptional == oldValue)
            {
                HotkeyProbeResult probe = HotkeyProbe.Probe(oldValue);
                if (!HotkeyOccupancyRules.ShouldAutoDisableUnavailableUnchanged(oldOptionalRegistered, oldOptional, requestedOptional, probe.Available))
                {
                    return false;
                }

                requestedOptional = null;
                AddAutoDisableWarning(label, oldValue);
                AppLog.Info($"settings auto-disable slot={slot.ToString().ToLowerInvariant()} gesture={oldValue.ToDisplayString()} action=cleared-probe err={probe.Error}");
                return true;
            }

            if (HotkeyOccupancyRules.ShouldAutoDisableCleared(oldOptionalRegistered, oldOptional, requestedOptional))
            {
                AddAutoDisableWarning(label, oldValue);
                AppLog.Info($"settings auto-disable slot={slot.ToString().ToLowerInvariant()} gesture={oldValue.ToDisplayString()} action=cleared-requested");
                return true;
            }

            return false;
        }

        HandleOptionalUnavailable(HotkeySlot.Fullscreen, oldFullscreen, oldFullscreenRegistered, ref newFullscreenGesture);
        HandleOptionalUnavailable(HotkeySlot.FixedRegion, oldFixedRegion, oldFixedRegionRegistered, ref newFixedRegionGesture);
        HandleOptionalUnavailable(HotkeySlot.QuickSave, oldQuickSave, oldQuickSaveRegistered, ref newQuickSaveGesture);
        HandleOptionalUnavailable(HotkeySlot.QuickPin, oldQuickPin, oldQuickPinRegistered, ref newQuickPinGesture);
        HandleOptionalUnavailable(HotkeySlot.QuickOcr, oldQuickOcr, oldQuickOcrRegistered, ref newQuickOcrGesture);
        HandleOptionalUnavailable(HotkeySlot.Gif, oldGif, oldGifRegistered, ref newGifGesture);
        if (!oldRegistered && newGesture == oldGesture)
        {
            HotkeyProbeResult primaryProbe = HotkeyProbe.Probe(newGesture);
            if (HotkeyOccupancyRules.ShouldSkipPrimaryRegistration(oldRegistered, oldGesture, newGesture, primaryProbe.Available))
            {
                skipRegister.Add(HotkeySlot.Primary);
                warning = CombineWarnings(warning, Loc.F($"截图热键 {newGesture.ToDisplayString()} 被其他程序占用，已保留该热键设置但暂不生效，可在设置中重新设置热键。"));
                AppLog.Info($"settings auto-disable slot=primary gesture={newGesture.ToDisplayString()} action=kept-probe err={primaryProbe.Error}");
            }
        }

        try
        {
            // v0.18：六个全局热键（截图 / 全屏 / 固定区域 / 截图并保存 / 截图并贴图 / 截图并 OCR）任一值变化时事务式重新注册；
            // 先释放本窗口已注册的热键，再按槽位顺序注册，任一失败均回滚六个热键并保留原设置。
            HotkeySetTransition transition = HotkeySetRules.BuildTransition(
                oldGesture,
                oldRegistered,
                oldFullscreen,
                oldFullscreenRegistered,
                oldFixedRegion,
                oldFixedRegionRegistered,
                oldQuickSave,
                oldQuickSaveRegistered,
                oldQuickPin,
                oldQuickPinRegistered,
                oldQuickOcr,
                oldQuickOcrRegistered,
                oldGif,
                oldGifRegistered,
                newGesture,
                newFullscreenGesture,
                newFixedRegionGesture,
                newQuickSaveGesture,
                newQuickPinGesture,
                newQuickOcrGesture,
                newGifGesture,
                skipRegister);
            if (transition.AnyValueChanged)
            {
                UnregisterAllHotkeys();
                foreach (HotkeyRegistrationTarget target in transition.RegisterOrder)
                {
                    bool ok = target.Slot switch
                    {
                        HotkeySlot.Primary => TryRegisterHotkey(target.Gesture),
                        HotkeySlot.Fullscreen => TryRegisterFullscreenHotkey(target.Gesture),
                        HotkeySlot.FixedRegion => TryRegisterFixedRegionHotkey(target.Gesture),
                        HotkeySlot.QuickSave => TryRegisterCaptureSaveHotkey(target.Gesture),
                        HotkeySlot.QuickPin => TryRegisterCapturePinHotkey(target.Gesture),
                        HotkeySlot.QuickOcr => TryRegisterCaptureOcrHotkey(target.Gesture),
                        _ => TryRegisterGifHotkey(target.Gesture),
                    };
                    if (ok)
                    {
                        continue;
                    }

                    int error = target.Slot switch
                    {
                        HotkeySlot.Primary => _lastHotkeyError,
                        HotkeySlot.Fullscreen => _lastFullscreenHotkeyError,
                        HotkeySlot.FixedRegion => _lastFixedRegionHotkeyError,
                        HotkeySlot.QuickSave => _lastCaptureSaveHotkeyError,
                        HotkeySlot.QuickPin => _lastCapturePinHotkeyError,
                        HotkeySlot.QuickOcr => _lastCaptureOcrHotkeyError,
                        _ => _lastGifHotkeyError,
                    };
                    RollbackHotkeys(oldHotkeys);
                    if (target.Slot == HotkeySlot.Primary)
                    {
                        bool rolledBack = _hotkeyRegistered;
                        string suffix = oldRegistered && !rolledBack ? Loc.T("（原热键重新注册失败，请重试或使用托盘菜单）") : string.Empty;
                        AppLog.Info($"settings apply failed reason=hotkey-occupied attempted={newGesture.ToDisplayString()} old={oldGesture.ToDisplayString()} err={error} rolledBack={rolledBack}");
                        return SettingsApplyResult.Fail(Loc.F($"热键 {newGesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(error)}）。已保留原热键 {oldGesture.ToDisplayString()}{suffix}，未保存任何更改。"));
                    }

                    if (target.Slot == HotkeySlot.Fullscreen)
                    {
                        string keepMessage = oldFullscreen is HotkeyGesture oldFs ? Loc.F($"已保留原全屏热键 {oldFs.ToDisplayString()}") : Loc.T("全屏截图热键保持禁用");
                        AppLog.Info($"settings apply failed reason=fullscreen-hotkey-occupied attempted={target.Gesture.ToDisplayString()} old={(oldFullscreen is HotkeyGesture ofs ? ofs.ToDisplayString() : "<disabled>")} err={error}");
                        return SettingsApplyResult.Fail(Loc.F($"全屏截图热键 {target.Gesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(error)}）。{keepMessage}，未保存任何更改。"));
                    }

                    if (target.Slot == HotkeySlot.FixedRegion)
                    {
                        string fixedKeep = oldFixedRegion is HotkeyGesture oldFx ? Loc.F($"已保留原固定区域热键 {oldFx.ToDisplayString()}") : Loc.T("固定区域截图热键保持禁用");
                        AppLog.Info($"settings apply failed reason=fixed-region-hotkey-occupied attempted={target.Gesture.ToDisplayString()} old={(oldFixedRegion is HotkeyGesture ofx ? ofx.ToDisplayString() : "<disabled>")} err={error}");
                        return SettingsApplyResult.Fail(Loc.F($"固定区域截图热键 {target.Gesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(error)}）。{fixedKeep}，未保存任何更改。"));
                    }

                    if (target.Slot == HotkeySlot.Gif)
                    {
                        string gifKeep = oldGif is HotkeyGesture oldGifGesture ? Loc.F($"已保留原 GIF 录屏热键 {oldGifGesture.ToDisplayString()}") : Loc.T("GIF 录屏热键保持禁用");
                        AppLog.Info($"settings apply failed reason=gif-hotkey-occupied attempted={target.Gesture.ToDisplayString()} old={(oldGif is HotkeyGesture og ? og.ToDisplayString() : "<disabled>")} err={error}");
                        return SettingsApplyResult.Fail(Loc.F($"GIF 录屏热键 {target.Gesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(error)}）。{gifKeep}，未保存任何更改。"));
                    }

                    (string label, string logReason, HotkeyGesture? oldQuick) = target.Slot switch
                    {
                        HotkeySlot.QuickSave => (Loc.T("截图并保存热键"), "quick-save-hotkey-occupied", oldQuickSave),
                        HotkeySlot.QuickPin => (Loc.T("截图并贴图热键"), "quick-pin-hotkey-occupied", oldQuickPin),
                        _ => (Loc.T("截图并 OCR 热键"), "quick-ocr-hotkey-occupied", oldQuickOcr),
                    };
                    string quickKeep = oldQuick is HotkeyGesture oldQ ? Loc.F($"已保留原{label} {oldQ.ToDisplayString()}") : Loc.F($"{label}保持禁用");
                    AppLog.Info($"settings apply failed reason={logReason} attempted={target.Gesture.ToDisplayString()} old={(oldQuick is HotkeyGesture oq ? oq.ToDisplayString() : "<disabled>")} err={error}");
                    return SettingsApplyResult.Fail(Loc.F($"{label} {target.Gesture.ToDisplayString()} 注册失败（{DescribeHotkeyError(error)}）。{quickKeep}，未保存任何更改。"));
                }

                _hotkey = newGesture;
                _fullscreenHotkey = newFullscreenGesture;
                _fixedRegionHotkey = newFixedRegionGesture;
                _captureSaveHotkey = newQuickSaveGesture;
                _capturePinHotkey = newQuickPinGesture;
                _captureOcrHotkey = newQuickOcrGesture;
                _gifHotkey = newGifGesture;
                hotkeyChanged = newGesture != oldGesture;
                fullscreenChanged = newFullscreenGesture != oldFullscreen;
                fixedRegionChanged = newFixedRegionGesture != oldFixedRegion;
                quickSaveChanged = newQuickSaveGesture != oldQuickSave;
                quickPinChanged = newQuickPinGesture != oldQuickPin;
                quickOcrChanged = newQuickOcrGesture != oldQuickOcr;
                gifChanged = newGifGesture != oldGif;
            }
            else
            {
                // 热键未变但当前有未注册项（例如之前被占用）：借保存设置重试一次；仍失败不阻塞其它设置保存，但提示警告。
                if (!oldRegistered && !skipRegister.Contains(HotkeySlot.Primary))
                {
                    if (TryRegisterHotkey(newGesture))
                    {
                        hotkeyChanged = true;
                    }
                    else
                    {
                        _hotkeyRegistered = false;
                        warning = CombineWarnings(warning, Loc.F($"截图热键 {newGesture.ToDisplayString()} 被其他程序占用，已保留该热键设置但暂不生效，可在设置中重新设置热键。"));
                        AppLog.Info($"settings auto-disable slot=primary gesture={newGesture.ToDisplayString()} action=kept-retry err={_lastHotkeyError}");
                    }
                }

                if (oldFullscreen is HotkeyGesture sameFullscreen && !oldFullscreenRegistered)
                {
                    if (TryRegisterFullscreenHotkey(sameFullscreen))
                    {
                        fullscreenChanged = true;
                    }
                    else
                    {
                        _fullscreenHotkey = null;
                        _fullscreenHotkeyRegistered = false;
                        warning = CombineWarnings(warning, Loc.F($"{HotkeySetRules.GetSlotDisplayName(HotkeySlot.Fullscreen)} { sameFullscreen.ToDisplayString() } 被其他程序占用，已禁用该热键，可在设置中重新设置。"));
                        AppLog.Info($"settings auto-disable slot=fullscreen gesture={ sameFullscreen.ToDisplayString() } action=cleared-retry err={_lastFullscreenHotkeyError}");
                    }
                }

                if (oldFixedRegion is HotkeyGesture sameFixedRegion && !oldFixedRegionRegistered)
                {
                    if (TryRegisterFixedRegionHotkey(sameFixedRegion))
                    {
                        fixedRegionChanged = true;
                    }
                    else
                    {
                        _fixedRegionHotkey = null;
                        _fixedRegionHotkeyRegistered = false;
                        warning = CombineWarnings(warning, Loc.F($"{HotkeySetRules.GetSlotDisplayName(HotkeySlot.FixedRegion)} { sameFixedRegion.ToDisplayString() } 被其他程序占用，已禁用该热键，可在设置中重新设置。"));
                        AppLog.Info($"settings auto-disable slot=fixedregion gesture={ sameFixedRegion.ToDisplayString() } action=cleared-retry err={_lastFixedRegionHotkeyError}");
                    }
                }

                if (oldQuickSave is HotkeyGesture sameQuickSave && !oldQuickSaveRegistered)
                {
                    if (TryRegisterCaptureSaveHotkey(sameQuickSave))
                    {
                        quickSaveChanged = true;
                    }
                    else
                    {
                        _captureSaveHotkey = null;
                        _captureSaveHotkeyRegistered = false;
                        warning = CombineWarnings(warning, Loc.F($"{HotkeySetRules.GetSlotDisplayName(HotkeySlot.QuickSave)} { sameQuickSave.ToDisplayString() } 被其他程序占用，已禁用该热键，可在设置中重新设置。"));
                        AppLog.Info($"settings auto-disable slot=quicksave gesture={ sameQuickSave.ToDisplayString() } action=cleared-retry err={_lastCaptureSaveHotkeyError}");
                    }
                }

                if (oldQuickPin is HotkeyGesture sameQuickPin && !oldQuickPinRegistered)
                {
                    if (TryRegisterCapturePinHotkey(sameQuickPin))
                    {
                        quickPinChanged = true;
                    }
                    else
                    {
                        _capturePinHotkey = null;
                        _capturePinHotkeyRegistered = false;
                        warning = CombineWarnings(warning, Loc.F($"{HotkeySetRules.GetSlotDisplayName(HotkeySlot.QuickPin)} { sameQuickPin.ToDisplayString() } 被其他程序占用，已禁用该热键，可在设置中重新设置。"));
                        AppLog.Info($"settings auto-disable slot=quickpin gesture={ sameQuickPin.ToDisplayString() } action=cleared-retry err={_lastCapturePinHotkeyError}");
                    }
                }

                if (oldQuickOcr is HotkeyGesture sameQuickOcr && !oldQuickOcrRegistered)
                {
                    if (TryRegisterCaptureOcrHotkey(sameQuickOcr))
                    {
                        quickOcrChanged = true;
                    }
                    else
                    {
                        _captureOcrHotkey = null;
                        _captureOcrHotkeyRegistered = false;
                        warning = CombineWarnings(warning, Loc.F($"{HotkeySetRules.GetSlotDisplayName(HotkeySlot.QuickOcr)} { sameQuickOcr.ToDisplayString() } 被其他程序占用，已禁用该热键，可在设置中重新设置。"));
                        AppLog.Info($"settings auto-disable slot=quickocr gesture={ sameQuickOcr.ToDisplayString() } action=cleared-retry err={_lastCaptureOcrHotkeyError}");
                    }
                }

                if (oldGif is HotkeyGesture sameGif && !oldGifRegistered)
                {
                    if (TryRegisterGifHotkey(sameGif))
                    {
                        gifChanged = true;
                    }
                    else
                    {
                        _gifHotkey = null;
                        _gifHotkeyRegistered = false;
                        warning = CombineWarnings(warning, Loc.F($"{HotkeySetRules.GetSlotDisplayName(HotkeySlot.Gif)} { sameGif.ToDisplayString() } 被其他程序占用，已禁用该热键，可在设置中重新设置。"));
                        AppLog.Info($"settings auto-disable slot=gif gesture={ sameGif.ToDisplayString() } action=cleared-retry err={_lastGifHotkeyError}");
                    }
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
                    RollbackHotkeys(oldHotkeys);
                    return SettingsApplyResult.Fail(Loc.T("设置开机自启失败：") + ex.Message + Loc.T(" 未保存任何更改。"));
                }
            }

            // 3) 写入 settings.json（同目录临时文件 + 覆盖移动）。
            PixelRect? normalizedFixedRegion = requested.FixedRegion is PixelRect requestedRegion && FixedRegionRules.IsValid(requestedRegion)
                ? requestedRegion
                : null;
            var final = requested with
            {
                Hotkey = _hotkey.ToDisplayString(),
                FullscreenHotkey = _fullscreenHotkey?.ToDisplayString() ?? string.Empty,
                FixedRegionHotkey = _fixedRegionHotkey?.ToDisplayString() ?? string.Empty,
                FixedRegion = normalizedFixedRegion,
                SaveDirectory = newDirectory,
                Autostart = autostartDesired,
                SnapThresholdPx = requested.SnapThresholdPx,
                FileNameTemplate = normalizedFileNameTemplate,
                CaptureDelaySeconds = requested.CaptureDelaySeconds,
                IncludeCursor = requested.IncludeCursor,
                HidePinsOnCapture = requested.HidePinsOnCapture,
                OcrLanguage = Enum.IsDefined(requested.OcrLanguage) ? requested.OcrLanguage : OcrLanguageMode.Auto,
                RestorePinsOnStartup = requested.RestorePinsOnStartup,
                SaveFormat = Enum.IsDefined(requested.SaveFormat) ? requested.SaveFormat : SaveFormat.Png,
                ImageQuality = Enum.IsDefined(requested.ImageQuality) ? requested.ImageQuality : ImageQuality.Medium,
                CaptureSaveHotkey = _captureSaveHotkey?.ToDisplayString() ?? string.Empty,
                CapturePinHotkey = _capturePinHotkey?.ToDisplayString() ?? string.Empty,
                CaptureOcrHotkey = _captureOcrHotkey?.ToDisplayString() ?? string.Empty,
                CustomCommand = normalizedCustomCommand,
                CustomCommandEnabled = requested.CustomCommandEnabled && normalizedCustomCommand.Length > 0,
                CustomCommandTrigger = Enum.IsDefined(requested.CustomCommandTrigger) ? requested.CustomCommandTrigger : CustomCommandTrigger.AfterSave,
                ImageHostUrl = normalizedImageHostUrl,
                ImageHostEnabled = requested.ImageHostEnabled && normalizedImageHostUrl.Length > 0,
                ImageHostHeaders = normalizedImageHostHeaders,
                ImageHostField = normalizedImageHostField,
                ImageHostLinkPath = normalizedImageHostLinkPath,
                ImageHostTrigger = Enum.IsDefined(requested.ImageHostTrigger) ? requested.ImageHostTrigger : ImageHostTrigger.Never,
                ThemeMode = Enum.IsDefined(requested.ThemeMode) ? requested.ThemeMode : CoreThemeMode.Light,
                UiLanguage = Enum.IsDefined(requested.UiLanguage) ? requested.UiLanguage : UiLanguage.ZhCn,
                GifHotkey = _gifHotkey?.ToDisplayString() ?? string.Empty,
                GifFps = AppSettings.IsValidGifFps(requested.GifFps) ? requested.GifFps : AppSettings.DefaultGifFps,
                GifMaxSeconds = AppSettings.IsValidGifMaxSeconds(requested.GifMaxSeconds) ? requested.GifMaxSeconds : AppSettings.DefaultGifMaxSeconds,
                GifScalePercent = AppSettings.IsValidGifScalePercent(requested.GifScalePercent) ? requested.GifScalePercent : AppSettings.DefaultGifScalePercent,
                AutoUpdateCheck = requested.AutoUpdateCheck,
                UpdateFeedUrl = normalizedUpdateFeedUrl,
                UpdateSkippedVersion = normalizedUpdateSkippedVersion,
                LastUpdateCheck = normalizedLastUpdateCheck,
                CustomColor = CustomColorRules.TryNormalizeCustomColor(requested.CustomColor, out string normalizedCustomColor)
                    ? normalizedCustomColor
                    : CustomColorRules.DefaultCustomColorHex,
                RecentCustomColors = CustomColorRules.TryNormalizeRecentColors(requested.RecentCustomColors, out string normalizedRecentCustomColors)
                    ? normalizedRecentCustomColors
                    : string.Empty,
            };

            try
            {
                _settingsStore.Save(final);
            }
            catch (Exception ex)
            {
                AppLog.Error("save settings.json failed", ex);
                RollbackHotkeys(oldHotkeys);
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

                return SettingsApplyResult.Fail(Loc.T("写入 settings.json 失败：") + ex.Message + Loc.T(" 未保存任何更改。"));
            }

            _settings = final;
            Loc.SetLanguage(final.UiLanguage);
            try
            {
                ApplyThemeForMode(final.ThemeMode, "settings");
            }
            catch (Exception themeEx)
            {
                AppLog.Error("apply theme after settings save failed", themeEx);
            }

            try
            {
                UiFontService.Apply(final.UiFont);
            }
            catch (Exception fontEx)
            {
                AppLog.Error("apply ui font failed", fontEx);
            }

            UpdateTrayHotkeyUi();
            AppLog.Info($"settings applied hotkey={_hotkey.ToDisplayString()} registered={_hotkeyRegistered} fullscreen={(string.IsNullOrEmpty(final.FullscreenHotkey) ? "<disabled>" : final.FullscreenHotkey)} fullscreenRegistered={_fullscreenHotkeyRegistered} fixedRegionHotkey={(string.IsNullOrEmpty(final.FixedRegionHotkey) ? "<disabled>" : final.FixedRegionHotkey)} fixedRegionRegistered={_fixedRegionHotkeyRegistered} fixedRegion={(final.FixedRegion is PixelRect fr ? $"({fr.X},{fr.Y},{fr.Width},{fr.Height})" : "<unset>")} delay={final.CaptureDelaySeconds} includeCursor={final.IncludeCursor} hidePins={final.HidePinsOnCapture} historyEnabled={final.HistoryEnabled} copyOnSave={final.CopyOnSave} autoSaveOnCopy={final.AutoSaveOnCopy} mosaicStyle={MosaicModes.ToSettingsValue(final.MosaicStyle)} mosaicSize={MosaicModes.ToSettingsValue(final.MosaicSize)} textSize={TextStyles.ToSettingsValue(final.TextSize)} textBackground={TextStyles.ToSettingsValue(final.TextBackground)} watermarkEnabled={final.WatermarkEnabled} watermarkText=\"{final.WatermarkText}\" watermarkPosition={WatermarkLayout.ToSettingsValue(final.WatermarkPosition)} watermarkOpacity={WatermarkLayout.ToSettingsValue(final.WatermarkOpacity)} ocrLanguage={OcrLanguageModes.ToSettingsValue(final.OcrLanguage)} restorePinsOnStartup={final.RestorePinsOnStartup} saveDirectory={(newDirectory is null ? "<default>" : newDirectory)} autostart={autostartDesired} magnifier={final.Magnifier} snap={final.Snap} threshold={final.SnapThresholdPx} toolbarLabels={final.ToolbarLabels} uiFont=\"{final.UiFont}\" fileNameTemplate=\"{final.FileNameTemplate}\" saveFormat={SaveFormats.ToSettingsValue(final.SaveFormat)} imageQuality={ImageQualities.ToSettingsValue(final.ImageQuality)} quickSaveHotkey={(string.IsNullOrEmpty(final.CaptureSaveHotkey) ? "<disabled>" : final.CaptureSaveHotkey)} quickSaveRegistered={_captureSaveHotkeyRegistered} quickPinHotkey={(string.IsNullOrEmpty(final.CapturePinHotkey) ? "<disabled>" : final.CapturePinHotkey)} quickPinRegistered={_capturePinHotkeyRegistered} quickOcrHotkey={(string.IsNullOrEmpty(final.CaptureOcrHotkey) ? "<disabled>" : final.CaptureOcrHotkey)} quickOcrRegistered={_captureOcrHotkeyRegistered} customCommandEnabled={final.CustomCommandEnabled} customCommandTrigger={ActionTriggers.ToSettingsValue(final.CustomCommandTrigger)} customCommandChars={final.CustomCommand.Length} imageHostEnabled={final.ImageHostEnabled} imageHostTrigger={ActionTriggers.ToSettingsValue(final.ImageHostTrigger)} imageHostField={final.ImageHostField} imageHostLinkPath={(string.IsNullOrEmpty(final.ImageHostLinkPath) ? "<body>" : final.ImageHostLinkPath)} imageHostUrlChars={final.ImageHostUrl.Length} imageHostHeaderLines={(string.IsNullOrEmpty(final.ImageHostHeaders) ? 0 : final.ImageHostHeaders.Count(c => c == '\n') + 1)} themeMode={CoreThemeModes.ToSettingsValue(final.ThemeMode)} uiLanguage={UiLanguages.ToSettingsValue(final.UiLanguage)} gifHotkey={(string.IsNullOrEmpty(final.GifHotkey) ? "<disabled>" : final.GifHotkey)} gifRegistered={_gifHotkeyRegistered} gifFps={final.GifFps} gifMaxSeconds={final.GifMaxSeconds} gifScale={final.GifScalePercent} autoUpdateCheck={final.AutoUpdateCheck} updateFeedSource={(string.IsNullOrEmpty(final.UpdateFeedUrl) ? "default" : "custom")} updateFeedUrlChars={final.UpdateFeedUrl.Length} updateSkippedVersion=\"{(string.IsNullOrEmpty(final.UpdateSkippedVersion) ? "<none>" : final.UpdateSkippedVersion)}\" lastUpdateCheck=\"{(string.IsNullOrEmpty(final.LastUpdateCheck) ? "<never>" : final.LastUpdateCheck)}\" warning={(warning is null ? "none" : warning)} hotkeyChanged={hotkeyChanged} fullscreenChanged={fullscreenChanged} fixedRegionChanged={fixedRegionChanged} quickSaveChanged={quickSaveChanged} quickPinChanged={quickPinChanged} quickOcrChanged={quickOcrChanged} gifChanged={gifChanged}");
            OnUpdateSettingsApplied(oldAutoUpdateCheck, "settings");
            return SettingsApplyResult.Ok(Loc.T("设置已保存"), warning);
        }
        catch (Exception ex)
        {
            AppLog.Error("apply settings failed", ex);
            RollbackHotkeys(oldHotkeys);
            return SettingsApplyResult.Fail(Loc.T("保存设置失败：") + ex.Message + Loc.T(" 未保存任何更改。"));
        }
    }

    private void UnregisterAllHotkeys()
    {
        if (_messageSource is null)
        {
            return;
        }

        UnregisterHotkeyId(HotkeyId, ref _hotkeyRegistered);
        UnregisterHotkeyId(FullscreenHotkeyId, ref _fullscreenHotkeyRegistered);
        UnregisterHotkeyId(FixedRegionHotkeyId, ref _fixedRegionHotkeyRegistered);
        UnregisterHotkeyId(QuickSaveHotkeyId, ref _captureSaveHotkeyRegistered);
        UnregisterHotkeyId(QuickPinHotkeyId, ref _capturePinHotkeyRegistered);
        UnregisterHotkeyId(QuickOcrHotkeyId, ref _captureOcrHotkeyRegistered);
        UnregisterHotkeyId(GifHotkeyId, ref _gifHotkeyRegistered);
    }

    private readonly record struct HotkeySnapshot(
        HotkeyGesture Primary,
        bool PrimaryRegistered,
        HotkeyGesture? Fullscreen,
        bool FullscreenRegistered,
        HotkeyGesture? FixedRegion,
        bool FixedRegionRegistered,
        HotkeyGesture? QuickSave,
        bool QuickSaveRegistered,
        HotkeyGesture? QuickPin,
        bool QuickPinRegistered,
        HotkeyGesture? QuickOcr,
        bool QuickOcrRegistered,
        HotkeyGesture? Gif,
        bool GifRegistered);

    private HotkeySnapshot CaptureHotkeySnapshot() => new(
        _hotkey,
        _hotkeyRegistered,
        _fullscreenHotkey,
        _fullscreenHotkeyRegistered,
        _fixedRegionHotkey,
        _fixedRegionHotkeyRegistered,
        _captureSaveHotkey,
        _captureSaveHotkeyRegistered,
        _capturePinHotkey,
        _capturePinHotkeyRegistered,
        _captureOcrHotkey,
        _captureOcrHotkeyRegistered,
        _gifHotkey,
        _gifHotkeyRegistered);

    /// <summary>v0.22：回滚七个热键（含 GIF 录屏）到保存前状态（注销当前，按原状态恢复注册）。</summary>
    private void RollbackHotkeys(HotkeySnapshot old)
    {
        if (_messageSource is not null)
        {
            UnregisterAllHotkeys();
            _hotkey = old.Primary;
            _fullscreenHotkey = old.Fullscreen;
            _fixedRegionHotkey = old.FixedRegion;
            _captureSaveHotkey = old.QuickSave;
            _capturePinHotkey = old.QuickPin;
            _captureOcrHotkey = old.QuickOcr;
            _gifHotkey = old.Gif;
            if (old.PrimaryRegistered)
            {
                TryRegisterHotkey(old.Primary);
            }

            if (old.FullscreenRegistered && old.Fullscreen is HotkeyGesture oldFs)
            {
                TryRegisterFullscreenHotkey(oldFs);
            }

            if (old.FixedRegionRegistered && old.FixedRegion is HotkeyGesture oldFx)
            {
                TryRegisterFixedRegionHotkey(oldFx);
            }

            if (old.QuickSaveRegistered && old.QuickSave is HotkeyGesture oldQs)
            {
                TryRegisterCaptureSaveHotkey(oldQs);
            }

            if (old.QuickPinRegistered && old.QuickPin is HotkeyGesture oldQp)
            {
                TryRegisterCapturePinHotkey(oldQp);
            }

            if (old.QuickOcrRegistered && old.QuickOcr is HotkeyGesture oldQo)
            {
                TryRegisterCaptureOcrHotkey(oldQo);
            }

            if (old.GifRegistered && old.Gif is HotkeyGesture oldGif)
            {
                TryRegisterGifHotkey(oldGif);
            }
        }
        else
        {
            _hotkey = old.Primary;
            _fullscreenHotkey = old.Fullscreen;
            _fixedRegionHotkey = old.FixedRegion;
            _captureSaveHotkey = old.QuickSave;
            _capturePinHotkey = old.QuickPin;
            _captureOcrHotkey = old.QuickOcr;
            _gifHotkey = old.Gif;
        }

        UpdateTrayHotkeyUi();
    }

    // ------------------------------------------------------------------ v0.15 历史 / 自动动作 / 贴图

    private static string GetHistoryDirectoryPath() => AppPaths.HistoryDirectory;

    private static string GetPinsDirectoryPath() => AppPaths.PinsDirectory;

    private PinManager EnsurePinManager()
    {
        _pinManager ??= new PinManager(
            () => _settings.SaveDirectory,
            () => _settings.FileNameTemplate,
            OnPinPngSaved,
            () => _settings.OcrLanguage,
            () => _settings.SaveFormat,
            () => _settings.ImageQuality,
            OnPinFileSaved);
        return _pinManager;
    }

    /// <summary>v0.17 托盘「取消贴图鼠标穿透」：恢复全部贴图交互（穿透不持久化）。</summary>
    private void CancelPinClickThrough()
    {
        int changed = _pinManager?.DisableAllClickThrough("tray") ?? 0;
        _tray?.ShowBalloon(
            AppBrand.Name,
            changed > 0 ? Loc.F($"已取消 {changed} 个贴图的鼠标穿透，可继续拖动/缩放/右键操作。") : Loc.T("当前没有开启鼠标穿透的贴图。"),
            warning: false);
    }

    /// <summary>贴图另存为成功后的回调：记录历史（PNG 副本，来源=贴图），并按「保存时同时复制到剪贴板」复制同一图像。</summary>
    private void OnPinPngSaved(BitmapSource image)
    {
        try
        {
            RecordHistory(image, HistorySource.Pin, "pin-save");
            if (AutoActionPolicy.ShouldCopyAfterSave(_settings.CopyOnSave, saveSucceeded: true, isAutoSave: false))
            {
                ClipboardWriter.Copy(image);
                AppLog.Info($"event=copy-on-save trigger=pin-save width={image.PixelWidth} height={image.PixelHeight} px");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("copy-on-save failed trigger=pin-save", ex);
            _tray?.ShowBalloon(Loc.T("复制失败"), Loc.T("贴图已保存，但复制到剪贴板失败：") + ex.Message, warning: true);
        }
    }

    /// <summary>v0.19：贴图另存为成功（含实际保存路径）后触发保存类自定义命令/图床上传。</summary>
    private void OnPinFileSaved(BitmapSource image, string savedPath)
    {
        NotifyPostActions(image, CaptureFileType.Pin, savedPath, ActionEventKind.Save, "pin-save");
    }

    private void OpenHistoryWindow()
    {
        if (_exiting)
        {
            return;
        }

        if (_session is not null)
        {
            AppLog.Info("history-window ignored reason=session-active");
            return;
        }

        if (_historyWindow is not null)
        {
            if (_historyWindow.WindowState == WindowState.Minimized)
            {
                _historyWindow.WindowState = WindowState.Normal;
            }

            _historyWindow.Activate();
            return;
        }

        _historyStore ??= new ScreenshotHistoryStore(GetHistoryDirectoryPath());
        try
        {
            var window = new HistoryWindow(
                _historyStore,
                OnHistoryPinRequested,
                () => _settings.SaveDirectory,
                () => _settings.FileNameTemplate,
                OnHistoryUploadRequested);
            _historyWindow = window;
            window.Closed += (_, _) =>
            {
                if (ReferenceEquals(_historyWindow, window))
                {
                    _historyWindow = null;
                }

                AppLog.Info("history-window closed");
            };
            AppLog.Info($"history-window open dir=\"{_historyStore.DirectoryPath}\" enabled={_settings.HistoryEnabled}");
            window.Show();
        }
        catch (Exception ex)
        {
            AppLog.Error("history window failed", ex);
            _historyWindow = null;
            _tray?.ShowBalloon(Loc.T("截图历史"), Loc.T("打开截图历史面板失败：") + ex.Message, warning: true);
        }
    }

    private void OnHistoryPinRequested(BitmapSource image)
    {
        ArgumentNullException.ThrowIfNull(image);
        PinManager pinManager = EnsurePinManager();
        PixelPoint cursor = GetCursorGlobalPoint();
        List<MonitorInfo> monitors = MonitorEnumerator.Enumerate();
        var layout = new MonitorLayout(monitors);
        int index = Math.Clamp(layout.FindMonitorIndex(cursor), 0, monitors.Count - 1);
        MonitorInfo monitor = monitors[index];
        int x = monitor.Bounds.X + Math.Max(0, (monitor.Bounds.Width - image.PixelWidth) / 2);
        int y = monitor.Bounds.Y + Math.Max(0, (monitor.Bounds.Height - image.PixelHeight) / 2);
        var origin = new PixelRect(x, y, image.PixelWidth, image.PixelHeight);
        pinManager.ShowPin(image, origin);
        AppLog.Info($"event=history-pinned width={image.PixelWidth} height={image.PixelHeight} bounds=({origin.X},{origin.Y},{origin.Width},{origin.Height}) px");
    }

    /// <summary>v0.24：截图工具栏自定义颜色选定后立即写回 settings.json（当前自定义颜色 + 最近使用列表）。</summary>
    private void OnOverlayCustomColorChanged(RgbColor color, IReadOnlyList<RgbColor> recentColors)
    {
        string hex = color.ToHex();
        string recent = CustomColorRules.FormatRecentColors(recentColors);
        AppSettings updated = _settings with { CustomColor = hex, RecentCustomColors = recent };
        try
        {
            _settingsStore?.Save(updated);
            _settings = updated;
            AppLog.Info($"custom-color saved color={hex} recent_count={recentColors.Count} recent=\"{recent}\"");
        }
        catch (Exception ex)
        {
            AppLog.Error("custom-color save failed", ex);
        }
    }

    /// <summary>记录一条截图历史（开关关闭不新增；失败只记日志不影响主流程）。</summary>
    private void RecordHistory(BitmapSource image, HistorySource source, string context)
    {
        if (!_settings.HistoryEnabled)
        {
            AppLog.Info($"event=history-skipped reason=disabled source={HistorySources.ToSettingsValue(source)} context={context}");
            return;
        }

        try
        {
            _historyStore ??= new ScreenshotHistoryStore(GetHistoryDirectoryPath());
            byte[] png = PngWriter.EncodeToBytes(image);
            HistoryAddResult result = _historyStore.Add(png, source, DateTimeOffset.Now, enabled: true);
            if (result.Added && result.Entry is not null)
            {
                AppLog.Info($"event=history-added id={result.Entry.Id} source={HistorySources.ToSettingsValue(source)} width={result.Entry.Width} height={result.Entry.Height} context={context}");
                _historyWindow?.Reload();
            }
            else
            {
                AppLog.Info($"event=history-add-failed source={HistorySources.ToSettingsValue(source)} context={context} disabled={result.Disabled} error=\"{result.Error}\"");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error($"history add failed source={HistorySources.ToSettingsValue(source)} context={context}", ex);
        }
    }

    /// <summary>保存成功后按「保存时同时复制到剪贴板」复制同一合成图（不由自动保存触发，防递归）。</summary>
    private void TryCopyAfterSave(BitmapSource image, string trigger)
    {
        if (!AutoActionPolicy.ShouldCopyAfterSave(_settings.CopyOnSave, saveSucceeded: true, isAutoSave: false))
        {
            return;
        }

        try
        {
            ClipboardWriter.Copy(image);
            AppLog.Info($"event=copy-on-save trigger={trigger} width={image.PixelWidth} height={image.PixelHeight} px");
        }
        catch (Exception ex)
        {
            AppLog.Error($"copy-on-save failed trigger={trigger}", ex);
            _tray?.ShowBalloon(Loc.T("复制失败"), Loc.T("图片已保存，但复制到剪贴板失败：") + ex.Message, warning: true);
        }
    }

    /// <summary>复制成功后按「复制时自动保存到保存目录」直接保存（当前保存格式/质量，模板/目录，冲突追加 _2/_3…，不覆盖；失败不影响复制）。</summary>
    private void TryAutoSaveAfterCopy(BitmapSource image, CaptureFileType fileType, string trigger, string? windowTitle = null, string? appName = null)
    {
        if (!AutoActionPolicy.ShouldAutoSaveAfterCopy(_settings.AutoSaveOnCopy, copySucceeded: true, isCopyOnSave: false))
        {
            return;
        }

        try
        {
            SaveFormat format = Enum.IsDefined(_settings.SaveFormat) ? _settings.SaveFormat : SaveFormat.Png;
            ImageQuality quality = Enum.IsDefined(_settings.ImageQuality) ? _settings.ImageQuality : ImageQuality.Medium;
            string directory = CaptureNaming.ResolveSaveDirectory(_settings.SaveDirectory);
            Directory.CreateDirectory(directory);
            string fileName = CaptureNaming.FormatFileName(DateTime.Now, fileType, _settings.FileNameTemplate, CaptureNaming.NextSequence(), format, image.PixelWidth, image.PixelHeight, windowTitle, appName);
            string path = AutoActionPolicy.ResolveUniquePath(directory, fileName);
            ImageWriter.Save(image, path, format, quality);
            AppLog.Info($"event=auto-save trigger={trigger} type={fileType} format={SaveFormats.ToSettingsValue(format)} quality={ImageQualities.ToSettingsValue(quality)} output={image.PixelWidth}x{image.PixelHeight} path=\"{path}\" window=\"{windowTitle}\" app=\"{appName}\" renamed={!string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase)}");
        }
        catch (Exception ex)
        {
            AppLog.Error($"auto-save failed trigger={trigger}", ex);
            _tray?.ShowBalloon(Loc.T("自动保存失败"), Loc.T("已复制到剪贴板，但自动保存图片失败：") + ex.Message, warning: true);
        }
    }

    // ------------------------------------------------------------------ 会话回调 / 退出

    private void OnSessionCompleted(CaptureSession session, SessionResult result)
    {
        if (ReferenceEquals(_session, session))
        {
            _session = null;
        }

        // 会话结束（复制/保存/贴图/长截图）：先恢复被临时隐藏的贴图，再处理本次输出（贴图结果在恢复后创建）。
        RestorePinsIfHidden("session-completed");

        try
        {
            // v0.16：文字水印在导出合成阶段统一叠加（覆盖层预览不叠加；复制/保存/长截图/贴图/历史/自动保存共用）。
            string watermarkContext = result.Kind switch
            {
                SessionOutputKind.Pin => "pin",
                SessionOutputKind.LongCopy => "long-copy",
                SessionOutputKind.LongSavePng => "long-save",
                SessionOutputKind.SavePng => "save",
                _ => "copy",
            };
            BitmapSource outputImage = ApplyWatermark(result.Image, watermarkContext);
            if (result.Kind == SessionOutputKind.Pin)
            {
                PinManager pinManager = EnsurePinManager();
                PixelRect origin = result.OriginRect;
                pinManager.ShowPin(outputImage, origin);
                AppLog.Info($"event=pinned width={outputImage.PixelWidth} height={outputImage.PixelHeight} bounds=({origin.X},{origin.Y},{origin.Width},{origin.Height}) px");
            }
            else if (result.SavePath is null)
            {
                ClipboardWriter.Copy(outputImage);
                AppLog.Info($"event=copied kind={result.Kind} width={outputImage.PixelWidth} height={outputImage.PixelHeight} px");
                bool isLong = result.Kind == SessionOutputKind.LongCopy;
                RecordHistory(outputImage, isLong ? HistorySource.LongCapture : HistorySource.Screenshot, isLong ? "long-copy" : "copy");
                TryAutoSaveAfterCopy(outputImage, isLong ? CaptureFileType.LongScreenshot : CaptureFileType.Screenshot, isLong ? "long-copy" : "copy", result.WindowTitle, result.AppName);
                NotifyPostActions(outputImage, isLong ? CaptureFileType.LongScreenshot : CaptureFileType.Screenshot, savedPath: null, ActionEventKind.Copy, isLong ? "long-copy" : "copy");
            }
            else
            {
                SaveFormat saveFormat = Enum.IsDefined(result.SaveFormat) ? result.SaveFormat : SaveFormat.Png;
                ImageQuality saveQuality = Enum.IsDefined(result.ImageQuality) ? result.ImageQuality : ImageQuality.Medium;
                ImageWriter.Save(outputImage, result.SavePath, saveFormat, saveQuality);
                AppLog.Info($"event=saved kind={result.Kind} path=\"{result.SavePath}\" width={outputImage.PixelWidth} height={outputImage.PixelHeight} format={SaveFormats.ToSettingsValue(saveFormat)} quality={ImageQualities.ToSettingsValue(saveQuality)} window=\"{result.WindowTitle}\" app=\"{result.AppName}\" px");
                bool isLong = result.Kind == SessionOutputKind.LongSavePng;
                RecordHistory(outputImage, isLong ? HistorySource.LongCapture : HistorySource.Screenshot, isLong ? "long-save" : "save");
                TryCopyAfterSave(outputImage, isLong ? "long-save" : "save");
                NotifyPostActions(outputImage, isLong ? CaptureFileType.LongScreenshot : CaptureFileType.Screenshot, result.SavePath, ActionEventKind.Save, isLong ? "long-save" : "save");
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("output failed", ex);
            _tray?.ShowBalloon(result.SavePath is null ? Loc.T("复制失败") : Loc.T("保存失败"), ex.Message, warning: true);
        }
    }

    private void OnSessionCanceled(CaptureSession session)
    {
        if (ReferenceEquals(_session, session))
        {
            _session = null;
        }

        RestorePinsIfHidden("session-canceled");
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
        CancelUpdateOperations("exit");
        try
        {
            _gifRecorder?.Cancel("exit");
            _gifRecorder = null;
        }
        catch (Exception ex)
        {
            AppLog.Error("cancel gif before exit failed", ex);
        }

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

        try
        {
            _countdown?.Cancel("exit");
        }
        catch (Exception ex)
        {
            AppLog.Error("cancel countdown before exit failed", ex);
        }

        _countdown = null;
        _session = null;
        // v0.17：必须在 Shutdown 关闭全部窗口之前保存仍存在的贴图（WPF 在 OnExit 前已关闭窗口并触发 pin Closed）。
        PersistPinsOnExit("exit-requested");
        Shutdown(0);
    }

    /// <summary>v0.17 退出时保存/清空贴图持久化（关闭开关时清空，不保留旧快照）。</summary>
    private void PersistPinsOnExit(string reason)
    {
        if (_pinsPersistedOnExit || _pinManager is null)
        {
            return;
        }

        _pinsPersistedOnExit = true;
        try
        {
            var pinStore = new PinStateStore(GetPinsDirectoryPath());
            if (_settings.RestorePinsOnStartup)
            {
                AppLog.Info($"pins persist-on-exit reason={reason} count={_pinManager.Count}");
                _pinManager.SaveToStore(pinStore);
            }
            else
            {
                AppLog.Info($"pins persist-on-exit reason={reason} cleared reason=restore-disabled");
                _pinManager.ClearStore(pinStore);
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("save pins on exit failed", ex);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _exiting = true;
        StopThemeWatchTimer();
        CancelUpdateOperations("on-exit");
        DisposeUpdateService();
        try
        {
            _gifRecorder?.Cancel("on-exit");
            _gifRecorder = null;
        }
        catch (Exception ex)
        {
            AppLog.Error("cancel gif in OnExit failed", ex);
        }

        // 若未经 ExitApplication 直接进入关闭流程，仍尽量保存当前贴图（通常此时窗口已被 WPF 关闭，列表为空则不动磁盘）。
        if (!_pinsPersistedOnExit && _pinManager is { Count: > 0 })
        {
            PersistPinsOnExit("on-exit");
        }

        try
        {
            _settingsWindow?.Close();
        }
        catch (Exception ex)
        {
            AppLog.Error("close settings in OnExit failed", ex);
        }

        _settingsWindow = null;

        try
        {
            _historyWindow?.Close();
        }
        catch (Exception ex)
        {
            AppLog.Error("close history in OnExit failed", ex);
        }

        _historyWindow = null;

        if (_countdown is not null)
        {
            try
            {
                _countdown.Cancel("on-exit");
            }
            catch (Exception ex)
            {
                AppLog.Error("cancel countdown in OnExit failed", ex);
            }

            _countdown = null;
        }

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

        RestorePinsIfHidden("exit");

        UnregisterAllHotkeys();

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
