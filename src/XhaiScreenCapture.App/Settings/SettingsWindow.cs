using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Hotkey;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.Core.Upgrade;
using AppThemeMode = XhaiScreenCapture.Core.Ui.ThemeMode;
using AppThemeModes = XhaiScreenCapture.Core.Ui.ThemeModes;

namespace XhaiScreenCapture.App.Settings;

/// <summary>保存设置回调结果：成功时 DialogResult=true 并关闭窗口；失败时窗口保持打开并显示 Message。</summary>
internal sealed record SettingsApplyResult(bool Success, string Message, string? Warning = null)
{
    public static SettingsApplyResult Ok(string? message = null, string? warning = null) => new(true, message ?? Loc.T("设置已保存"), warning);

    public static SettingsApplyResult Fail(string message) => new(false, message);
}

/// <summary>v0.24 界面语言即时预览：关闭当前设置窗口并由 App 以同一声明式状态重开新窗口（保留草稿、当前页、滚动位置与窗口位置）。</summary>
internal sealed record SettingsWindowRestartState(
    AppSettings Draft,
    int PageIndex,
    double[] VerticalOffsets,
    double[] HorizontalOffsets,
    double WindowLeft,
    double WindowTop,
    string ThresholdText,
    string UpdateFeedUrlText,
    string UpdateStatusMessage,
    string ErrorMessage);

/// <summary>
/// 设置窗口（v0.9 风格 A · 精致浅色）：900×600 DIP 固定尺寸；左侧 206 DIP 导航（无重复品牌标题块、无左侧竖条，
/// 小图标 + 选中浅蓝渐变底；底部版本胶囊含作者署名），右侧页头（淡蓝图标块 + 标题 + 说明）+ 白色圆角卡片 + 固定底部取消/保存。
/// 5 个分类：截图与热键（立体键帽热键 + 快捷键速查；状态仅保留右侧胶囊）/ 保存 / 功能开关 / 界面与外观 /
/// 关于（hero 含作者；功能一览由 Core FeatureCatalog 渲染，页面内滚动）；切换分类保留未保存输入。
/// 全部校验/回滚/实时探测/字体预览/持久化语义与 v0.4–v0.8 保持一致，保留原有 UIA 名称并补齐新控件中文 UIA 名。
/// </summary>
internal sealed class SettingsWindow : Window
{
    private const double WindowWidthDip = 900;
    private const double WindowHeightDip = 600;
    private const double NavWidthDip = 206;

    private enum StatusTone
    {
        Muted,
        Success,
        Warning,
        Danger,
    }

    private enum SettingsPage
    {
        Hotkey,
        Save,
        Switches,
        Appearance,
        About,
    }

    private static (string NavName, string Title, string Subtitle, string IconPath)[] PageMeta => new[]
    {
        (
            Loc.T("设置分类 截图与热键"),
            Loc.T("截图与热键"),
            Loc.T("点击“保存”后立即生效并写入 settings.json；点击“取消”或关闭窗口不修改任何设置。"),
            "M1.5 4.2 A1.5 1.5 0 0 1 3 2.7 H13 A1.5 1.5 0 0 1 14.5 4.2 V11.8 A1.5 1.5 0 0 1 13 13.3 H3 A1.5 1.5 0 0 1 1.5 11.8 Z M3.8 6 H4 M6 6 H6.2 M8.2 6 H8.4 M10.4 6 H10.6 M12.6 6 H12.8 M4.5 9.4 H11.5"
        ),
        (
            Loc.T("设置分类 保存"),
            Loc.T("保存"),
            Loc.T("保存目录、保存格式与图片质量、文件名模板；保存后立即用于截图 / 长截图 / 贴图另存为、自动保存与快捷动作。"),
            "M1.8 4.5 A1 1 0 0 1 2.8 3.5 H5.8 L7.2 5 H13.2 A1 1 0 0 1 14.2 6 V11.8 A1 1 0 0 1 13.2 12.8 H2.8 A1 1 0 0 1 1.8 11.8 Z"
        ),
        (
            Loc.T("设置分类 功能开关"),
            Loc.T("功能开关"),
            Loc.T("常用开关与吸附参数；点击“保存”后立即生效。"),
            "M1.8 5 H8.5 M11.6 5 H14.2 M1.8 11 H4.3 M7.4 11 H14.2 M10 1.8 A1.8 1.8 0 1 1 9.99 1.8 Z M5.8 7.8 A1.8 1.8 0 1 1 5.79 7.8 Z"
        ),
        (
            Loc.T("设置分类 界面与外观"),
            Loc.T("界面与外观"),
            Loc.T("界面字体应用于设置页、OCR 结果面板、长截图 HUD、工具栏文字/提示与消息框；托盘原生菜单跟随系统字体。"),
            "M3 13 L7.4 3 H8.8 L13.2 13 M4.8 9.8 H11.3"
        ),
        (
            Loc.T("设置分类 关于"),
            Loc.T("关于"),
            Loc.T("版本、作者与完整功能一览。"),
            "M8 1.5 A6.5 6.5 0 1 1 7.99 1.5 Z M8 7.2 V11.6 M8 4.8 V5.1"
        ),
    };

    /// <summary>v0.18 快捷动作热键紧凑行（键帽 + 隐藏输入框 + 录制/清空 + 状态胶囊 + 警示条）。</summary>
    private sealed class QuickHotkeyRow
    {
        public HotkeySlot Slot;
        public string CommandName = string.Empty;
        public string LogName = string.Empty;
        public TextBox Box = null!;
        public StackPanel KeycapPanel = null!;
        public Grid Host = null!;
        public Button RecordButton = null!;
        public Button ClearButton = null!;
        public Border StatusPill = null!;
        public Border StatusPillDot = null!;
        public TextBlock StatusPillText = null!;
        public Border WarningBorder = null!;
        public System.Windows.Shapes.Path WarningIcon = null!;
        public TextBlock WarningText = null!;
        public HotkeyGesture? InitialGesture;
        public bool InitialRegistered;
        public bool Available = true;
        public bool AutoDisable;
        public bool Recording;
        public string BeforeRecording = string.Empty;
    }

    private readonly Func<AppSettings, bool, SettingsApplyResult> _apply;
    private readonly string _defaultDirectory = CaptureNaming.GetDefaultDirectory();
    private readonly HotkeyGesture _initialHotkeyGesture;
    private readonly bool _initialHotkeyRegistered;
    private readonly HotkeyGesture? _initialFullscreenGesture;
    private readonly bool _initialFullscreenRegistered;
    private readonly HotkeyGesture? _initialFixedRegionGesture;
    private readonly bool _initialFixedRegionRegistered;
    private readonly HotkeyGesture? _initialGifGesture;
    private readonly bool _initialGifRegistered;
    private readonly Func<PixelRect?> _pickFixedRegion;
    private readonly IReadOnlyList<UiFontEntry> _installedFonts;
    private readonly Action<AppThemeMode>? _previewTheme;
    private readonly Action<string>? _previewFont;
    private readonly string _customColor;
    private readonly string _recentCustomColors;

    /// <summary>用户点击语言按钮请求即时预览的新语言；非空时窗口已 Close，由 App 重开并切换全局语言。</summary>
    public UiLanguage? RequestedPreviewLanguage { get; private set; }

    /// <summary>语言即时预览重开所需的草稿/页面/滚动/窗口位置状态。</summary>
    public SettingsWindowRestartState? PendingRestartState { get; private set; }

    private Grid _backdropRoot = null!;
    private Grid _layoutRoot = null!;
    private Border _pageIconTile = null!;
    private System.Windows.Shapes.Path _pageIconPath = null!;
    private TextBlock _pageTitle = null!;
    private TextBlock _pageSubtitle = null!;
    private Button[] _navButtons = null!;
    private UIElement[] _pageViews = null!;

    // 热键页
    private TextBox _hotkeyBox = null!;
    private StackPanel _keycapPanel = null!;
    private Grid _hotkeyHost = null!;
    private Button _recordButton = null!;
    private Border _hotkeyWarningBorder = null!;
    private System.Windows.Shapes.Path _hotkeyWarningIcon = null!;
    private TextBlock _hotkeyWarningText = null!;
    private Border _hotkeyStatusPill = null!;
    private Border _hotkeyStatusPillDot = null!;
    private TextBlock _hotkeyStatusPillText = null!;

    // v0.14 全屏截图热键
    private TextBox _fullscreenHotkeyBox = null!;
    private StackPanel _fullscreenKeycapPanel = null!;
    private Grid _fullscreenHotkeyHost = null!;
    private Button _fullscreenRecordButton = null!;
    private Button _fullscreenClearButton = null!;
    private Border _fullscreenWarningBorder = null!;
    private System.Windows.Shapes.Path _fullscreenWarningIcon = null!;
    private TextBlock _fullscreenWarningText = null!;
    private Border _fullscreenStatusPill = null!;
    private Border _fullscreenStatusPillDot = null!;
    private TextBlock _fullscreenStatusPillText = null!;
    private bool _fullscreenHotkeyAvailable = true;
    private bool _fullscreenHotkeyAutoDisable;

    // v0.16 固定区域截图（区域值 + 第三个全局热键）
    private TextBlock _fixedRegionValueText = null!;
    private Button _pickFixedRegionButton = null!;
    private Button _clearFixedRegionButton = null!;
    private TextBox _fixedRegionHotkeyBox = null!;
    private StackPanel _fixedRegionKeycapPanel = null!;
    private Grid _fixedRegionHotkeyHost = null!;
    private Button _fixedRegionRecordButton = null!;
    private Button _fixedRegionClearButton = null!;
    private Border _fixedRegionWarningBorder = null!;
    private System.Windows.Shapes.Path _fixedRegionWarningIcon = null!;
    private TextBlock _fixedRegionWarningText = null!;
    private Border _fixedRegionStatusPill = null!;
    private Border _fixedRegionStatusPillDot = null!;
    private TextBlock _fixedRegionStatusPillText = null!;
    private bool _fixedRegionHotkeyAvailable = true;
    private bool _fixedRegionHotkeyAutoDisable;
    private PixelRect? _fixedRegion;
    private bool _recordingFixedRegion;
    private string _fixedRegionHotkeyBeforeRecording = string.Empty;

    // v0.22 GIF 录屏（热键 + 录制参数）
    private TextBox _gifHotkeyBox = null!;
    private StackPanel _gifKeycapPanel = null!;
    private Grid _gifHotkeyHost = null!;
    private Button _gifRecordButton = null!;
    private Button _gifClearButton = null!;
    private Border _gifWarningBorder = null!;
    private System.Windows.Shapes.Path _gifWarningIcon = null!;
    private TextBlock _gifWarningText = null!;
    private Border _gifStatusPill = null!;
    private Border _gifStatusPillDot = null!;
    private TextBlock _gifStatusPillText = null!;
    private bool _gifHotkeyAvailable = true;
    private bool _gifHotkeyAutoDisable;
    private bool _recordingGif;
    private string _gifHotkeyBeforeRecording = string.Empty;
    private int _gifFps = AppSettings.DefaultGifFps;
    private readonly Dictionary<int, Button> _gifFpsButtons = new();
    private int _gifMaxSeconds = AppSettings.DefaultGifMaxSeconds;
    private readonly Dictionary<int, Button> _gifMaxSecondsButtons = new();
    private int _gifScalePercent = AppSettings.DefaultGifScalePercent;
    private readonly Dictionary<int, Button> _gifScaleButtons = new();

    // v0.23 在线自动更新（关于页更新卡）
    private CheckBox _autoUpdateCheckBox = null!;
    private TextBox _updateFeedUrlBox = null!;
    private Button _updateRestoreDefaultButton = null!;
    private Button _updateCheckButton = null!;
    private Button _updateClearSkippedButton = null!;
    private TextBlock _updateStatusText = null!;
    private string _updateLastCheck = string.Empty;
    private string _updateSkippedVersion = string.Empty;
    private string _updateStatusMessage = string.Empty;
    private bool _updateChecking;
    private readonly Func<string, Task>? _checkUpdateNow;

    // v0.18 快捷动作热键（截图并保存 / 截图并贴图 / 截图并 OCR）
    private readonly QuickHotkeyRow[] _quickRows = new QuickHotkeyRow[3];

    // v0.18 保存格式 / 图片质量
    private SaveFormat _saveFormat = SaveFormat.Png;
    private ImageQuality _imageQuality = ImageQuality.Medium;
    private readonly Dictionary<SaveFormat, Button> _saveFormatButtons = new();
    private readonly Dictionary<ImageQuality, Button> _imageQualityButtons = new();
    private TextBlock _saveFormatHint = null!;
    private TextBlock _imageQualityHint = null!;

    // v0.14 延时截图
    private readonly Dictionary<int, Button> _delayButtons = new();
    private int _delaySeconds;

    // 保存页
    private TextBox _saveDirBox = null!;
    private TextBlock _saveDirInfo = null!;
    private Border _saveDirStatusPill = null!;
    private Border _saveDirStatusDot = null!;
    private TextBlock _saveDirStatusText = null!;
    private TextBox _fileNameTemplateBox = null!;
    private Button _fileNameTemplateResetButton = null!;
    private TextBlock _fileNameTemplateHint = null!;
    private Border _fileNameTemplateStatusPill = null!;
    private Border _fileNameTemplateStatusDot = null!;
    private TextBlock _fileNameTemplateStatusText = null!;
    private readonly TextBlock[] _fileNamePreviewTexts = new TextBlock[3];

    // 功能开关页
    private CheckBox _autostartBox = null!;
    private CheckBox _magnifierBox = null!;
    private CheckBox _snapBox = null!;
    private CheckBox _includeCursorBox = null!;
    private CheckBox _hidePinsBox = null!;
    private CheckBox _historyEnabledBox = null!;
    private CheckBox _copyOnSaveBox = null!;
    private CheckBox _autoSaveOnCopyBox = null!;
    private readonly Dictionary<MosaicStyle, Button> _mosaicStyleButtons = new();
    private readonly Dictionary<MosaicSize, Button> _mosaicSizeButtons = new();
    private MosaicStyle _mosaicStyle = MosaicStyle.Pixelate;
    private MosaicSize _mosaicSize = MosaicSize.Medium;
    private readonly Dictionary<TextSize, Button> _textSizeButtons = new();
    private readonly Dictionary<TextBackground, Button> _textBackgroundButtons = new();
    private TextSize _textSize = TextSize.Medium;
    private TextBackground _textBackground = TextBackground.None;
    private CheckBox _watermarkEnabledBox = null!;
    private TextBox _watermarkTextBox = null!;
    private readonly Dictionary<WatermarkPosition, Button> _watermarkPositionButtons = new();
    private readonly Dictionary<WatermarkOpacity, Button> _watermarkOpacityButtons = new();
    private WatermarkPosition _watermarkPosition = WatermarkPosition.BottomRight;
    private WatermarkOpacity _watermarkOpacity = WatermarkOpacity.Medium;
    private readonly Dictionary<OcrLanguageMode, Button> _ocrLanguageButtons = new();
    private OcrLanguageMode _ocrLanguage = OcrLanguageMode.Auto;
    private CheckBox _restorePinsOnStartupBox = null!;
    private TextBox _thresholdBox = null!;
    private Button _thresholdMinusButton = null!;
    private Button _thresholdPlusButton = null!;

    // v0.19 自定义动作 / 图床上传
    private CheckBox _customCommandEnabledBox = null!;
    private TextBox _customCommandBox = null!;
    private CustomCommandTrigger _customCommandTrigger = CustomCommandTrigger.AfterSave;
    private readonly Dictionary<CustomCommandTrigger, Button> _customCommandTriggerButtons = new();
    private CheckBox _imageHostEnabledBox = null!;
    private TextBox _imageHostUrlBox = null!;
    private TextBox _imageHostHeadersBox = null!;
    private TextBox _imageHostFieldBox = null!;
    private TextBox _imageHostLinkPathBox = null!;
    private ImageHostTrigger _imageHostTrigger = ImageHostTrigger.Never;
    private readonly Dictionary<ImageHostTrigger, Button> _imageHostTriggerButtons = new();

    // 界面与外观页
    private AppThemeMode _themeMode = AppThemeMode.Light;
    private readonly Dictionary<AppThemeMode, Button> _themeButtons = new();
    private UiLanguage _uiLanguage = UiLanguage.ZhCn;
    private readonly Dictionary<UiLanguage, Button> _uiLanguageButtons = new();
    private CheckBox _toolbarLabelsBox = null!;
    private TextBox _fontBox = null!;
    private Button _fontDropButton = null!;
    private Popup _fontPopup = null!;
    private ListBox _fontList = null!;
    private TextBlock _fontHint = null!;
    private Border _fontStatusPill = null!;
    private Border _fontStatusDot = null!;
    private Border _fontPreviewBorder = null!;
    private TextBlock _fontPreviewText = null!;

    // 底部
    private TextBlock _errorText = null!;
    private Button _saveButton = null!;
    private Button _cancelButton = null!;

    private bool _recording;
    private bool _recordingFullscreen;
    private string _hotkeyBeforeRecording = string.Empty;
    private string _fullscreenHotkeyBeforeRecording = string.Empty;
    private bool _hotkeyAvailable = true;
    private bool _fontSyncing;
    private SettingsPage _currentPage = SettingsPage.Hotkey;

    public SettingsWindow(
        AppSettings current,
        bool autostartEnabledActual,
        bool hotkeyRegistered,
        bool fullscreenHotkeyRegistered,
        bool fixedRegionHotkeyRegistered,
        bool captureSaveHotkeyRegistered,
        bool capturePinHotkeyRegistered,
        bool captureOcrHotkeyRegistered,
        Func<PixelRect?>? pickFixedRegion,
        Func<AppSettings, bool, SettingsApplyResult> apply,
        bool gifHotkeyRegistered = false,
        Func<string, Task>? checkUpdateNow = null,
        Action<AppThemeMode>? previewTheme = null,
        Action<string>? previewFont = null,
        AppSettings? runtimeInitial = null,
        SettingsWindowRestartState? restart = null)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(apply);
        _apply = apply;
        _previewTheme = previewTheme;
        _previewFont = previewFont;
        _pickFixedRegion = pickFixedRegion ?? (() => null);
        _checkUpdateNow = checkUpdateNow;
        _customColor = CustomColorRules.TryNormalizeCustomColor(current.CustomColor, out string normalizedCustomColor)
            ? normalizedCustomColor
            : CustomColorRules.DefaultCustomColorHex;
        _recentCustomColors = CustomColorRules.TryNormalizeRecentColors(current.RecentCustomColors, out string normalizedRecentCustomColors)
            ? normalizedRecentCustomColors
            : string.Empty;
        _updateLastCheck = SettingsCodec.TryNormalizeLastUpdateCheck(current.LastUpdateCheck, out string normalizedLastCheck) ? normalizedLastCheck : string.Empty;
        _updateSkippedVersion = SettingsCodec.TryNormalizeUpdateSkippedVersion(current.UpdateSkippedVersion, out string normalizedSkipped) ? normalizedSkipped : string.Empty;

        // v0.24：语言即时预览重开时 current 是界面草稿（可能含未保存编辑），
        // 热键“初始值/是否已注册”的基线必须仍以运行时真实热键（runtimeInitial）为准。
        AppSettings hotkeyBaseline = runtimeInitial ?? current;
        _initialHotkeyGesture = HotkeyGesture.TryParse(hotkeyBaseline.Hotkey, out HotkeyGesture parsedInitial, out _)
            ? parsedInitial
            : HotkeyGesture.Default;
        _initialHotkeyRegistered = hotkeyRegistered;
        _initialFullscreenGesture = HotkeyGesture.TryParse(hotkeyBaseline.FullscreenHotkey, out HotkeyGesture parsedFullscreenInitial, out _)
            ? parsedFullscreenInitial
            : null;
        _initialFullscreenRegistered = fullscreenHotkeyRegistered;
        _initialFixedRegionGesture = HotkeyGesture.TryParse(hotkeyBaseline.FixedRegionHotkey, out HotkeyGesture parsedFixedInitial, out _)
            ? parsedFixedInitial
            : null;
        _initialFixedRegionRegistered = fixedRegionHotkeyRegistered;
        _initialGifGesture = HotkeyGesture.TryParse(hotkeyBaseline.GifHotkey, out HotkeyGesture parsedGifInitial, out _)
            ? parsedGifInitial
            : null;
        _initialGifRegistered = gifHotkeyRegistered;
        _gifFps = AppSettings.IsValidGifFps(current.GifFps) ? current.GifFps : AppSettings.DefaultGifFps;
        _gifMaxSeconds = AppSettings.IsValidGifMaxSeconds(current.GifMaxSeconds) ? current.GifMaxSeconds : AppSettings.DefaultGifMaxSeconds;
        _gifScalePercent = AppSettings.IsValidGifScalePercent(current.GifScalePercent) ? current.GifScalePercent : AppSettings.DefaultGifScalePercent;
        _fixedRegion = current.FixedRegion is PixelRect existingRegion && FixedRegionRules.IsValid(existingRegion)
            ? existingRegion
            : null;
        _textSize = Enum.IsDefined(current.TextSize) ? current.TextSize : TextSize.Medium;
        _textBackground = Enum.IsDefined(current.TextBackground) ? current.TextBackground : TextBackground.None;
        _watermarkPosition = Enum.IsDefined(current.WatermarkPosition) ? current.WatermarkPosition : WatermarkPosition.BottomRight;
        _watermarkOpacity = Enum.IsDefined(current.WatermarkOpacity) ? current.WatermarkOpacity : WatermarkOpacity.Medium;
        _ocrLanguage = Enum.IsDefined(current.OcrLanguage) ? current.OcrLanguage : OcrLanguageMode.Auto;
        _delaySeconds = AppSettings.IsValidCaptureDelay(current.CaptureDelaySeconds)
            ? current.CaptureDelaySeconds
            : AppSettings.DefaultCaptureDelaySeconds;
        _mosaicStyle = Enum.IsDefined(current.MosaicStyle) ? current.MosaicStyle : MosaicStyle.Pixelate;
        _mosaicSize = Enum.IsDefined(current.MosaicSize) ? current.MosaicSize : MosaicSize.Medium;
        _saveFormat = Enum.IsDefined(current.SaveFormat) ? current.SaveFormat : SaveFormat.Png;
        _imageQuality = Enum.IsDefined(current.ImageQuality) ? current.ImageQuality : ImageQuality.Medium;
        _customCommandTrigger = Enum.IsDefined(current.CustomCommandTrigger) ? current.CustomCommandTrigger : CustomCommandTrigger.AfterSave;
        _imageHostTrigger = Enum.IsDefined(current.ImageHostTrigger) ? current.ImageHostTrigger : ImageHostTrigger.Never;
        _themeMode = Enum.IsDefined(current.ThemeMode) ? (AppThemeMode)current.ThemeMode : AppThemeMode.Light;
        _uiLanguage = Enum.IsDefined(current.UiLanguage) ? current.UiLanguage : UiLanguage.ZhCn;
        _installedFonts = UiFontCatalog.Installed;

        Title = AppBrand.WindowTitle(Loc.T("设置"));
        Width = WindowWidthDip;
        Height = WindowHeightDip;
        SizeToContent = SizeToContent.Manual;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = restart is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.Manual;
        if (restart is not null)
        {
            Left = restart.WindowLeft;
            Top = restart.WindowTop;
        }
        ShowInTaskbar = true;
        MaxWidth = SystemParameters.PrimaryScreenWidth;
        MaxHeight = SystemParameters.PrimaryScreenHeight;
        FontFamily = AppTheme.FontFamily;
        FontSize = 13;
        Foreground = AppTheme.TextBrush;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        // ---- 截图与热键页控件 ----
        _keycapPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        _hotkeyHost = new Grid
        {
            MinWidth = 120,
            MaxWidth = 280,
            Height = 44,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _hotkeyHost.Children.Add(_keycapPanel);

        _hotkeyBox = new TextBox
        {
            Height = 42,
            MaxLength = 64,
            Opacity = 0,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            FontSize = 14,
        };
        AppTheme.StyleTextBox(_hotkeyBox);
        _hotkeyBox.FontSize = 14;
        _hotkeyBox.Padding = new Thickness(10, 0, 10, 0);
        _hotkeyBox.Text = current.Hotkey;
        AutomationProperties.SetName(_hotkeyBox, Loc.T("热键输入框"));
        _hotkeyHost.Children.Add(_hotkeyBox);
        _hotkeyBox.GotKeyboardFocus += (_, _) => UpdateHotkeyInputVisibility();
        _hotkeyBox.LostKeyboardFocus += (_, _) => UpdateHotkeyInputVisibility();

        _recordButton = AppTheme.CreateButton(Loc.T("录制热键"), AppButtonKind.Primary, Loc.IsEnglish ? 116 : 96, 38);
        AutomationProperties.SetName(_recordButton, Loc.T("录制热键"));
        AppTheme.SetToolTip(_recordButton, Loc.T("录制新的全局热键组合"));
        _recordButton.Click += (_, _) =>
        {
            if (_recording && !_recordingFullscreen && !_recordingFixedRegion && FindRecordingQuickRow() is null)
            {
                StopRecording(restoreOriginal: false);
            }
            else
            {
                if (_recording)
                {
                    StopRecording(restoreOriginal: true);
                }

                StartRecording(fullscreen: false);
            }
        };

        _hotkeyStatusPill = CreateStatusPill(out _hotkeyStatusPillDot, out _hotkeyStatusPillText);

        _hotkeyWarningIcon = AppTheme.CreateIcon("M8 2.2 L14.5 13 H1.5 Z M8 6.4 V9.6 M8 11.4 V11.5", 15, AppTheme.DangerBrush, 1.8);
        _hotkeyWarningIcon.VerticalAlignment = VerticalAlignment.Top;
        _hotkeyWarningIcon.Margin = new Thickness(0, 2, 8, 0);
        _hotkeyWarningIcon.Stretch = Stretch.Uniform;
        _hotkeyWarningText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.DangerBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var bannerContent = new StackPanel { Orientation = Orientation.Horizontal };
        bannerContent.Children.Add(_hotkeyWarningIcon);
        bannerContent.Children.Add(_hotkeyWarningText);
        _hotkeyWarningBorder = new Border
        {
            Background = AppTheme.DangerSoftBrush,
            BorderBrush = AppTheme.DangerBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(11, 8, 11, 8),
            Margin = new Thickness(0, 10, 0, 0),
            Child = bannerContent,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true,
        };

        // v0.14 全屏截图热键控件（与主热键同款键帽 + 录制 + 实时占用探测）
        _fullscreenKeycapPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        _fullscreenHotkeyHost = new Grid
        {
            MinWidth = 120,
            MaxWidth = 280,
            Height = 44,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _fullscreenHotkeyHost.Children.Add(_fullscreenKeycapPanel);
        _fullscreenHotkeyBox = new TextBox
        {
            Height = 42,
            MaxLength = 64,
            Opacity = 0,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            FontSize = 14,
        };
        AppTheme.StyleTextBox(_fullscreenHotkeyBox);
        _fullscreenHotkeyBox.FontSize = 14;
        _fullscreenHotkeyBox.Padding = new Thickness(10, 0, 10, 0);
        _fullscreenHotkeyBox.Text = current.FullscreenHotkey;
        AutomationProperties.SetName(_fullscreenHotkeyBox, Loc.T("全屏热键输入框"));
        _fullscreenHotkeyHost.Children.Add(_fullscreenHotkeyBox);
        _fullscreenHotkeyBox.GotKeyboardFocus += (_, _) => UpdateFullscreenHotkeyInputVisibility();
        _fullscreenHotkeyBox.LostKeyboardFocus += (_, _) => UpdateFullscreenHotkeyInputVisibility();

        _fullscreenRecordButton = AppTheme.CreateButton(Loc.T("录制全屏热键"), AppButtonKind.Primary, Loc.IsEnglish ? 166 : 118, 38);
        AutomationProperties.SetName(_fullscreenRecordButton, Loc.T("录制全屏热键"));
        AppTheme.SetToolTip(_fullscreenRecordButton, Loc.T("录制新的全屏截图全局热键组合"));
        _fullscreenRecordButton.Click += (_, _) =>
        {
            if (_recording && _recordingFullscreen)
            {
                StopRecording(restoreOriginal: false);
            }
            else
            {
                if (_recording)
                {
                    StopRecording(restoreOriginal: true);
                }

                StartRecording(fullscreen: true);
            }
        };

        _fullscreenClearButton = AppTheme.CreateButton(Loc.T("清空"), AppButtonKind.Ghost, 64, 38);
        AutomationProperties.SetName(_fullscreenClearButton, Loc.T("清空全屏热键"));
        AppTheme.SetToolTip(_fullscreenClearButton, Loc.T("留空以禁用全屏截图热键"));
        _fullscreenClearButton.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: true);
            }

            _fullscreenHotkeyBox.Text = string.Empty;
            ValidateAllHotkeys();
            _fullscreenHotkeyBox.Focus();
        };

        _fullscreenStatusPill = CreateStatusPill(out _fullscreenStatusPillDot, out _fullscreenStatusPillText);
        _fullscreenWarningIcon = AppTheme.CreateIcon("M8 2.2 L14.5 13 H1.5 Z M8 6.4 V9.6 M8 11.4 V11.5", 15, AppTheme.DangerBrush, 1.8);
        _fullscreenWarningIcon.VerticalAlignment = VerticalAlignment.Top;
        _fullscreenWarningIcon.Margin = new Thickness(0, 2, 8, 0);
        _fullscreenWarningIcon.Stretch = Stretch.Uniform;
        _fullscreenWarningText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.DangerBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var fullscreenBannerContent = new StackPanel { Orientation = Orientation.Horizontal };
        fullscreenBannerContent.Children.Add(_fullscreenWarningIcon);
        fullscreenBannerContent.Children.Add(_fullscreenWarningText);
        _fullscreenWarningBorder = new Border
        {
            Background = AppTheme.DangerSoftBrush,
            BorderBrush = AppTheme.DangerBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(11, 8, 11, 8),
            Margin = new Thickness(0, 10, 0, 0),
            Child = fullscreenBannerContent,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true,
        };

        // v0.14 延时截图选项（无延时 / 3 秒 / 5 秒 / 10 秒）
        foreach (int seconds in AppSettings.CaptureDelayOptions)
        {
            string delayLabel = seconds == 0 ? Loc.T("无延时") : Loc.F($"{seconds} 秒");
            Button delayButton = AppTheme.CreateButton(delayLabel, AppButtonKind.Secondary, 84, 34);
            AutomationProperties.SetName(delayButton, Loc.F($"延时截图 {delayLabel}"));
            int capturedSeconds = seconds;
            delayButton.Click += (_, _) => SelectDelaySeconds(capturedSeconds);
            _delayButtons[seconds] = delayButton;
        }

        UpdateDelayButtonVisuals();

        // v0.16 固定区域截图控件（当前值 + 框选/清除 + 固定区域热键录制/清空/探测）
        _fixedRegionValueText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetName(_fixedRegionValueText, Loc.T("固定区域当前值"));
        _pickFixedRegionButton = AppTheme.CreateButton(Loc.T("框选固定区域…"), AppButtonKind.Secondary, Loc.IsEnglish ? 164 : 132, 34);
        AutomationProperties.SetName(_pickFixedRegionButton, Loc.T("框选固定区域"));
        AppTheme.SetToolTip(_pickFixedRegionButton, Loc.T("打开覆盖层框选固定区域（仅矩形）；Enter 确认，Esc 取消"));
        _pickFixedRegionButton.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: true);
            }

            ShowError(string.Empty);
            PixelRect? picked = _pickFixedRegion();
            if (picked is PixelRect region && FixedRegionRules.IsValid(region))
            {
                _fixedRegion = region;
                UpdateFixedRegionValueText();
                AppLog.Info($"settings fixed-region picked=({region.X},{region.Y},{region.Width},{region.Height})");
            }
            else
            {
                AppLog.Info("settings fixed-region pick canceled");
            }

            Activate();
            Focus();
        };

        _clearFixedRegionButton = AppTheme.CreateButton(Loc.T("清除固定区域"), AppButtonKind.Ghost, Loc.IsEnglish ? 152 : 118, 34);
        AutomationProperties.SetName(_clearFixedRegionButton, Loc.T("清除固定区域"));
        AppTheme.SetToolTip(_clearFixedRegionButton, Loc.T("清除已保存的固定区域（点击“保存”后生效）"));
        _clearFixedRegionButton.Click += (_, _) =>
        {
            _fixedRegion = null;
            UpdateFixedRegionValueText();
            AppLog.Info("settings fixed-region cleared pending");
        };

        _fixedRegionKeycapPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        _fixedRegionHotkeyHost = new Grid
        {
            MinWidth = 120,
            MaxWidth = 280,
            Height = 44,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _fixedRegionHotkeyHost.Children.Add(_fixedRegionKeycapPanel);
        _fixedRegionHotkeyBox = new TextBox
        {
            Height = 42,
            MaxLength = 64,
            Opacity = 0,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            FontSize = 14,
        };
        AppTheme.StyleTextBox(_fixedRegionHotkeyBox);
        _fixedRegionHotkeyBox.FontSize = 14;
        _fixedRegionHotkeyBox.Padding = new Thickness(10, 0, 10, 0);
        _fixedRegionHotkeyBox.Text = current.FixedRegionHotkey;
        AutomationProperties.SetName(_fixedRegionHotkeyBox, Loc.T("固定区域热键输入框"));
        _fixedRegionHotkeyHost.Children.Add(_fixedRegionHotkeyBox);
        _fixedRegionHotkeyBox.GotKeyboardFocus += (_, _) => UpdateFixedRegionHotkeyInputVisibility();
        _fixedRegionHotkeyBox.LostKeyboardFocus += (_, _) => UpdateFixedRegionHotkeyInputVisibility();
        _fixedRegionHotkeyBox.TextChanged += OnFixedRegionHotkeyTextChanged;

        _fixedRegionRecordButton = AppTheme.CreateButton(Loc.T("录制固定区域热键"), AppButtonKind.Primary, Loc.IsEnglish ? 200 : 142, 38);
        AutomationProperties.SetName(_fixedRegionRecordButton, Loc.T("录制固定区域热键"));
        AppTheme.SetToolTip(_fixedRegionRecordButton, Loc.T("录制固定区域截图的全局热键组合"));
        _fixedRegionRecordButton.Click += (_, _) =>
        {
            if (_recording && _recordingFixedRegion)
            {
                StopRecording(restoreOriginal: false);
            }
            else
            {
                if (_recording)
                {
                    StopRecording(restoreOriginal: true);
                }

                StartRecording(fullscreen: false, fixedRegion: true);
            }
        };

        _fixedRegionClearButton = AppTheme.CreateButton(Loc.T("清空"), AppButtonKind.Ghost, 64, 38);
        AutomationProperties.SetName(_fixedRegionClearButton, Loc.T("清空固定区域热键"));
        AppTheme.SetToolTip(_fixedRegionClearButton, Loc.T("留空以禁用固定区域截图热键"));
        _fixedRegionClearButton.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: true);
            }

            _fixedRegionHotkeyBox.Text = string.Empty;
            ValidateAllHotkeys();
            _fixedRegionHotkeyBox.Focus();
        };

        _fixedRegionStatusPill = CreateStatusPill(out _fixedRegionStatusPillDot, out _fixedRegionStatusPillText);
        _fixedRegionWarningIcon = AppTheme.CreateIcon("M8 2.2 L14.5 13 H1.5 Z M8 6.4 V9.6 M8 11.4 V11.5", 15, AppTheme.DangerBrush, 1.8);
        _fixedRegionWarningIcon.VerticalAlignment = VerticalAlignment.Top;
        _fixedRegionWarningIcon.Margin = new Thickness(0, 2, 8, 0);
        _fixedRegionWarningIcon.Stretch = Stretch.Uniform;
        _fixedRegionWarningText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.DangerBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var fixedRegionBannerContent = new StackPanel { Orientation = Orientation.Horizontal };
        fixedRegionBannerContent.Children.Add(_fixedRegionWarningIcon);
        fixedRegionBannerContent.Children.Add(_fixedRegionWarningText);
        _fixedRegionWarningBorder = new Border
        {
            Background = AppTheme.DangerSoftBrush,
            BorderBrush = AppTheme.DangerBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(11, 8, 11, 8),
            Margin = new Thickness(0, 10, 0, 0),
            Child = fixedRegionBannerContent,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true,
        };
        UpdateFixedRegionValueText();

        // v0.22 GIF 录屏热键与录制参数控件
        _gifKeycapPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        _gifHotkeyHost = new Grid
        {
            MinWidth = 120,
            MaxWidth = 280,
            Height = 44,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _gifHotkeyHost.Children.Add(_gifKeycapPanel);
        _gifHotkeyBox = new TextBox
        {
            Height = 42,
            MaxLength = 64,
            Opacity = 0,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            FontSize = 14,
        };
        AppTheme.StyleTextBox(_gifHotkeyBox);
        _gifHotkeyBox.FontSize = 14;
        _gifHotkeyBox.Padding = new Thickness(10, 0, 10, 0);
        _gifHotkeyBox.Text = current.GifHotkey;
        AutomationProperties.SetName(_gifHotkeyBox, Loc.T("GIF 热键输入框"));
        _gifHotkeyHost.Children.Add(_gifHotkeyBox);
        _gifHotkeyBox.GotKeyboardFocus += (_, _) => UpdateGifHotkeyInputVisibility();
        _gifHotkeyBox.LostKeyboardFocus += (_, _) => UpdateGifHotkeyInputVisibility();
        _gifHotkeyBox.TextChanged += OnGifHotkeyTextChanged;

        _gifRecordButton = AppTheme.CreateButton(Loc.T("录制 GIF 录屏热键"), AppButtonKind.Primary, Loc.IsEnglish ? 198 : 150, 38);
        AutomationProperties.SetName(_gifRecordButton, Loc.T("录制 GIF 录屏热键"));
        AppTheme.SetToolTip(_gifRecordButton, Loc.T("录制新的 GIF 录屏全局热键组合"));
        _gifRecordButton.Click += (_, _) =>
        {
            if (_recording && _recordingGif)
            {
                StopRecording(restoreOriginal: false);
            }
            else
            {
                if (_recording)
                {
                    StopRecording(restoreOriginal: true);
                }

                StartRecording(fullscreen: false, gif: true);
            }
        };

        _gifClearButton = AppTheme.CreateButton(Loc.T("清空"), AppButtonKind.Ghost, 64, 38);
        AutomationProperties.SetName(_gifClearButton, Loc.T("清空 GIF 录屏热键"));
        AppTheme.SetToolTip(_gifClearButton, Loc.T("留空以禁用 GIF 录屏热键"));
        _gifClearButton.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: true);
            }

            _gifHotkeyBox.Text = string.Empty;
            ValidateAllHotkeys();
            _gifHotkeyBox.Focus();
        };

        _gifStatusPill = CreateStatusPill(out _gifStatusPillDot, out _gifStatusPillText);
        _gifWarningIcon = AppTheme.CreateIcon("M8 2.2 L14.5 13 H1.5 Z M8 6.4 V9.6 M8 11.4 V11.5", 15, AppTheme.DangerBrush, 1.8);
        _gifWarningIcon.VerticalAlignment = VerticalAlignment.Top;
        _gifWarningIcon.Margin = new Thickness(0, 2, 8, 0);
        _gifWarningIcon.Stretch = Stretch.Uniform;
        _gifWarningText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.DangerBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var gifBannerContent = new StackPanel { Orientation = Orientation.Horizontal };
        gifBannerContent.Children.Add(_gifWarningIcon);
        gifBannerContent.Children.Add(_gifWarningText);
        _gifWarningBorder = new Border
        {
            Background = AppTheme.DangerSoftBrush,
            BorderBrush = AppTheme.DangerBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(11, 8, 11, 8),
            Margin = new Thickness(0, 10, 0, 0),
            Child = gifBannerContent,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true,
        };

        foreach (int fps in AppSettings.GifFpsOptions)
        {
            string label = $"{fps} fps";
            Button fpsButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? 78 : 70, 34);
            fpsButton.Margin = new Thickness(0, 0, 6, 0);
            AutomationProperties.SetName(fpsButton, Loc.F($"GIF 帧率 {label}"));
            int capturedFps = fps;
            fpsButton.Click += (_, _) => SelectGifFps(capturedFps);
            _gifFpsButtons[fps] = fpsButton;
        }

        foreach (int seconds in AppSettings.GifMaxSecondsOptions)
        {
            string label = Loc.F($"{seconds} 秒");
            Button secondsButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, 76, 34);
            secondsButton.Margin = new Thickness(0, 0, 6, 0);
            AutomationProperties.SetName(secondsButton, Loc.F($"GIF 最长时长 {label}"));
            int capturedSeconds = seconds;
            secondsButton.Click += (_, _) => SelectGifMaxSeconds(capturedSeconds);
            _gifMaxSecondsButtons[seconds] = secondsButton;
        }

        foreach (int scale in AppSettings.GifScalePercentOptions)
        {
            string label = $"{scale}%";
            Button scaleButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, 76, 34);
            scaleButton.Margin = new Thickness(0, 0, 6, 0);
            AutomationProperties.SetName(scaleButton, Loc.F($"GIF 输出缩放 {label}"));
            int capturedScale = scale;
            scaleButton.Click += (_, _) => SelectGifScale(capturedScale);
            _gifScaleButtons[scale] = scaleButton;
        }

        UpdateGifOptionButtonVisuals();

        // v0.18 三个快捷动作热键行（构造顺序与注册顺序一致）
        InitializeQuickHotkeyRow(0, HotkeySlot.QuickSave, Loc.T("截图并保存"), "quick-save-hotkey", current.CaptureSaveHotkey, hotkeyBaseline.CaptureSaveHotkey, captureSaveHotkeyRegistered);
        InitializeQuickHotkeyRow(1, HotkeySlot.QuickPin, Loc.T("截图并贴图"), "quick-pin-hotkey", current.CapturePinHotkey, hotkeyBaseline.CapturePinHotkey, capturePinHotkeyRegistered);
        InitializeQuickHotkeyRow(2, HotkeySlot.QuickOcr, Loc.T("截图并 OCR"), "quick-ocr-hotkey", current.CaptureOcrHotkey, hotkeyBaseline.CaptureOcrHotkey, captureOcrHotkeyRegistered);

        // v0.15 马赛克样式 / 强度分段按钮
        foreach (MosaicStyle style in MosaicModes.AllStyles)
        {
            string label = style == MosaicStyle.GaussianBlur ? Loc.T("高斯模糊") : Loc.T("像素化");
            Button styleButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? (style == MosaicStyle.GaussianBlur ? 130 : 96) : (style == MosaicStyle.GaussianBlur ? 92 : 82), 34);
            AutomationProperties.SetName(styleButton, Loc.F($"马赛克样式 {label}"));
            MosaicStyle capturedStyle = style;
            styleButton.Click += (_, _) => SelectMosaicStyle(capturedStyle);
            _mosaicStyleButtons[style] = styleButton;
        }

        foreach (MosaicSize size in MosaicModes.AllSizes)
        {
            string label = size switch
            {
                MosaicSize.Small => Loc.T("小"),
                MosaicSize.Medium => Loc.T("中"),
                _ => Loc.T("大"),
            };
            Button sizeButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? 78 : 64, 34);
            AutomationProperties.SetName(sizeButton, Loc.F($"马赛克强度 {label}"));
            MosaicSize capturedSize = size;
            sizeButton.Click += (_, _) => SelectMosaicSize(capturedSize);
            _mosaicSizeButtons[size] = sizeButton;
        }

        UpdateMosaicButtonVisuals();

        // v0.16 文字标注字号 / 底色分段按钮
        foreach (TextSize size in TextStyles.AllSizes)
        {
            string label = size switch
            {
                TextSize.Small => Loc.T("小"),
                TextSize.Medium => Loc.T("中"),
                _ => Loc.T("大"),
            };
            Button sizeButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? 78 : 64, 34);
            AutomationProperties.SetName(sizeButton, Loc.F($"文字标注字号 {label}"));
            TextSize capturedSize = size;
            sizeButton.Click += (_, _) => SelectTextSize(capturedSize);
            _textSizeButtons[size] = sizeButton;
        }

        foreach (TextBackground background in TextStyles.AllBackgrounds)
        {
            string label = background switch
            {
                TextBackground.None => Loc.T("无"),
                TextBackground.White => Loc.T("白底"),
                _ => Loc.T("黑底"),
            };
            Button backgroundButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? 78 : (background == TextBackground.None ? 64 : 74), 34);
            AutomationProperties.SetName(backgroundButton, Loc.F($"文字标注底色 {label}"));
            TextBackground capturedBackground = background;
            backgroundButton.Click += (_, _) => SelectTextBackground(capturedBackground);
            _textBackgroundButtons[background] = backgroundButton;
        }

        // v0.16 水印控件
        _watermarkEnabledBox = CreateCheckBox(Loc.T("启用文字水印"), current.WatermarkEnabled);
        _watermarkTextBox = CreateTextBox(Loc.T("水印文字输入框"));
        _watermarkTextBox.Height = 34;
        _watermarkTextBox.MaxLength = AppSettings.MaxWatermarkTextLength;
        _watermarkTextBox.Text = current.WatermarkText;
        _watermarkTextBox.Padding = new Thickness(10, 0, 10, 0);

        foreach (WatermarkPosition position in WatermarkLayout.AllPositions)
        {
            string label = position switch
            {
                WatermarkPosition.BottomRight => Loc.T("右下"),
                WatermarkPosition.BottomLeft => Loc.T("左下"),
                WatermarkPosition.TopRight => Loc.T("右上"),
                WatermarkPosition.TopLeft => Loc.T("左上"),
                _ => Loc.T("平铺"),
            };
            Button positionButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? 104 : 64, 34);
            AutomationProperties.SetName(positionButton, Loc.F($"水印位置 {label}"));
            WatermarkPosition capturedPosition = position;
            positionButton.Click += (_, _) => SelectWatermarkPosition(capturedPosition);
            _watermarkPositionButtons[position] = positionButton;
        }

        foreach (WatermarkOpacity opacity in WatermarkLayout.AllOpacities)
        {
            string label = opacity switch
            {
                WatermarkOpacity.Light => Loc.T("浅 25%"),
                WatermarkOpacity.Medium => Loc.T("中 45%"),
                _ => Loc.T("深 65%"),
            };
            Button opacityButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? 104 : 78, 34);
            AutomationProperties.SetName(opacityButton, Loc.F($"水印透明度 {label}"));
            WatermarkOpacity capturedOpacity = opacity;
            opacityButton.Click += (_, _) => SelectWatermarkOpacity(capturedOpacity);
            _watermarkOpacityButtons[opacity] = opacityButton;
        }

        foreach (OcrLanguageMode language in OcrLanguageModes.AllModes)
        {
            string label = language switch
            {
                OcrLanguageMode.ChineseSimplified => Loc.T("简体中文"),
                OcrLanguageMode.English => Loc.T("英文"),
                _ => Loc.T("自动（中文优先）"),
            };
            Button languageButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? (language == OcrLanguageMode.Auto ? 148 : 92) : (language == OcrLanguageMode.Auto ? 126 : 88), 34);
            AutomationProperties.SetName(languageButton, Loc.F($"OCR 识别语言 {label}"));
            OcrLanguageMode capturedLanguage = language;
            languageButton.Click += (_, _) => SelectOcrLanguage(capturedLanguage);
            _ocrLanguageButtons[language] = languageButton;
        }

        UpdateTextStyleButtonVisuals();
        UpdateWatermarkButtonVisuals();
        UpdateOcrLanguageButtonVisuals();

        // v0.19 自定义动作 / 图床上传控件
        _customCommandEnabledBox = CreateCheckBox(Loc.T("启用自定义命令"), current.CustomCommandEnabled);
        _customCommandBox = CreateTextBox(Loc.T("自定义命令输入框"));
        _customCommandBox.Height = 36;
        _customCommandBox.MaxLength = CustomCommandRules.MaxCommandLength;
        _customCommandBox.Padding = new Thickness(10, 0, 10, 0);
        _customCommandBox.FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI");
        _customCommandBox.FontSize = 12.5;
        _customCommandBox.Text = current.CustomCommand;
        AppTheme.SetToolTip(_customCommandBox, Loc.T("命令模板，例如 powershell -NoProfile -File D:\\scripts\\upload.ps1 \"{file}\""));

        _imageHostEnabledBox = CreateCheckBox(Loc.T("启用图床上传"), current.ImageHostEnabled);
        _imageHostUrlBox = CreateTextBox(Loc.T("图床上传地址输入框"));
        _imageHostUrlBox.Height = 36;
        _imageHostUrlBox.MaxLength = ImageHostRules.MaxUrlLength;
        _imageHostUrlBox.Padding = new Thickness(10, 0, 10, 0);
        _imageHostUrlBox.FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI");
        _imageHostUrlBox.FontSize = 12.5;
        _imageHostUrlBox.Text = current.ImageHostUrl;
        AppTheme.SetToolTip(_imageHostUrlBox, Loc.T("仅支持 http/https 上传地址；不会写入日志"));

        _imageHostHeadersBox = new TextBox
        {
            Height = 76,
            MaxLength = ImageHostRules.MaxHeadersLength,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.NoWrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalContentAlignment = VerticalAlignment.Top,
            Padding = new Thickness(10, 7, 10, 7),
            FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI"),
            FontSize = 12.5,
        };
        AppTheme.StyleTextBox(_imageHostHeadersBox);
        AutomationProperties.SetName(_imageHostHeadersBox, Loc.T("图床请求头输入框"));
        _imageHostHeadersBox.Text = (current.ImageHostHeaders ?? string.Empty).Replace("\r\n", "\n");
        AppTheme.SetToolTip(_imageHostHeadersBox, Loc.T("每行 Name: Value，可空；例如 Authorization: Bearer xxx；不会写入日志"));

        _imageHostFieldBox = CreateTextBox(Loc.T("图床文件字段名输入框"));
        _imageHostFieldBox.Height = 34;
        _imageHostFieldBox.MaxLength = ImageHostRules.MaxFieldNameLength;
        _imageHostFieldBox.Padding = new Thickness(10, 0, 10, 0);
        _imageHostFieldBox.Text = string.IsNullOrWhiteSpace(current.ImageHostField) ? ImageHostRules.DefaultFieldName : current.ImageHostField;

        _imageHostLinkPathBox = CreateTextBox(Loc.T("图床响应链接字段输入框"));
        _imageHostLinkPathBox.Height = 34;
        _imageHostLinkPathBox.MaxLength = ImageHostRules.MaxLinkPathLength;
        _imageHostLinkPathBox.Padding = new Thickness(10, 0, 10, 0);
        _imageHostLinkPathBox.FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI");
        _imageHostLinkPathBox.Text = current.ImageHostLinkPath;

        foreach (CustomCommandTrigger trigger in Enum.GetValues<CustomCommandTrigger>())
        {
            string label = ActionTriggers.GetDisplayName(trigger);
            Button triggerButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? (trigger == CustomCommandTrigger.AfterSaveAndCopy ? 152 : 100) : (trigger == CustomCommandTrigger.AfterSaveAndCopy ? 118 : 74), 34);
            AutomationProperties.SetName(triggerButton, Loc.F($"自定义命令触发时机 {label}"));
            CustomCommandTrigger captured = trigger;
            triggerButton.Click += (_, _) => SelectCustomCommandTrigger(captured);
            _customCommandTriggerButtons[trigger] = triggerButton;
        }

        foreach (ImageHostTrigger trigger in Enum.GetValues<ImageHostTrigger>())
        {
            string label = ActionTriggers.GetDisplayName(trigger);
            double width = Loc.IsEnglish
                ? (trigger == ImageHostTrigger.AfterSaveAndCopy ? 152 : 100)
                : trigger switch
                {
                    ImageHostTrigger.Never => 74,
                    ImageHostTrigger.AfterSaveAndCopy => 118,
                    _ => 74,
                };
            Button triggerButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, width, 34);
            AutomationProperties.SetName(triggerButton, Loc.F($"图床上传时机 {label}"));
            ImageHostTrigger captured = trigger;
            triggerButton.Click += (_, _) => SelectImageHostTrigger(captured);
            _imageHostTriggerButtons[trigger] = triggerButton;
        }

        UpdateCustomCommandTriggerVisuals();
        UpdateImageHostTriggerVisuals();

        // v0.18 保存格式 / 图片质量分段按钮
        foreach (SaveFormat format in SaveFormats.All)
        {
            string label = SaveFormats.GetDisplayName(format);
            Button formatButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, 78, 34);
            AutomationProperties.SetName(formatButton, Loc.F($"保存格式 {label}"));
            AppTheme.SetToolTip(formatButton, format switch
            {
                SaveFormat.Png => Loc.T("PNG：无损，保留透明通道（默认）"),
                SaveFormat.Jpg => Loc.T("JPG：有损压缩，透明像素合成到白底，按图片质量档位 65/80/92 编码"),
                _ => Loc.T("WebP：有损压缩，保留透明通道，按图片质量档位 65/80/92 编码"),
            });
            SaveFormat capturedFormat = format;
            formatButton.Click += (_, _) => SelectSaveFormat(capturedFormat);
            _saveFormatButtons[format] = formatButton;
        }

        foreach (ImageQuality quality in ImageQualities.All)
        {
            string label = ImageQualities.GetDisplayName(quality);
            Button qualityButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, Loc.IsEnglish ? 78 : 64, 34);
            AutomationProperties.SetName(qualityButton, Loc.F($"图片质量 {label}"));
            AppTheme.SetToolTip(qualityButton, Loc.F($"质量档位 {ImageQualities.GetLevel(quality)}（仅 JPG / WebP 生效）"));
            ImageQuality capturedQuality = quality;
            qualityButton.Click += (_, _) => SelectImageQuality(capturedQuality);
            _imageQualityButtons[quality] = qualityButton;
        }

        _saveFormatHint = AppTheme.CreateText(string.Empty, 12, AppTheme.MutedBrush);
        _saveFormatHint.LineHeight = 18;
        _saveFormatHint.TextWrapping = TextWrapping.Wrap;
        _saveFormatHint.Margin = new Thickness(0, 7, 0, 0);
        _imageQualityHint = AppTheme.CreateText(string.Empty, 12, AppTheme.MutedBrush);
        _imageQualityHint.LineHeight = 18;
        _imageQualityHint.TextWrapping = TextWrapping.Wrap;
        _imageQualityHint.Margin = new Thickness(0, 7, 0, 0);
        UpdateSaveFormatButtonVisuals();
        UpdateImageQualityButtonVisuals();
        UpdateSaveFormatHints();

        // ---- 保存页控件 ----
        _saveDirBox = CreateTextBox(Loc.T("保存目录输入框"));
        _saveDirBox.Height = 36;
        _saveDirBox.MaxLength = 512;
        _saveDirBox.Padding = new Thickness(32, 0, 11, 0);
        _saveDirBox.Text = current.SaveDirectory ?? string.Empty;
        _saveDirBox.TextChanged += (_, _) => UpdateSaveDirectoryInfo();

        _saveDirStatusPill = CreateStatusPill(out _saveDirStatusDot, out _saveDirStatusText);
        _saveDirInfo = AppTheme.CreateText(string.Empty, 12, AppTheme.MutedBrush);
        _saveDirInfo.LineHeight = 19;
        _saveDirInfo.Margin = new Thickness(0, 9, 0, 0);
        UpdateSaveDirectoryInfo();

        // v0.8 截图文件命名格式
        _fileNameTemplateBox = CreateTextBox(Loc.T("截图文件命名格式输入框"));
        _fileNameTemplateBox.Height = 36;
        _fileNameTemplateBox.MaxLength = 256;
        _fileNameTemplateBox.Text = current.FileNameTemplate;
        AutomationProperties.SetName(_fileNameTemplateBox, Loc.T("截图文件命名格式输入框"));
        _fileNameTemplateResetButton = AppTheme.CreateButton(Loc.T("恢复默认"), AppButtonKind.Ghost, Loc.IsEnglish ? 124 : 88, 36);
        _fileNameTemplateResetButton.Padding = new Thickness(8, 0, 8, 0);
        AutomationProperties.SetName(_fileNameTemplateResetButton, Loc.T("恢复默认文件名格式"));
        AppTheme.SetToolTip(_fileNameTemplateResetButton, Loc.F($"恢复默认文件名模板：{AppSettings.DefaultFileNameTemplate}"));
        _fileNameTemplateResetButton.Click += (_, _) =>
        {
            _fileNameTemplateBox.Text = AppSettings.DefaultFileNameTemplate;
            _fileNameTemplateBox.CaretIndex = _fileNameTemplateBox.Text.Length;
            UpdateFileNameTemplatePreview();
            _fileNameTemplateBox.Focus();
        };
        _fileNameTemplateStatusPill = CreateStatusPill(out _fileNameTemplateStatusDot, out _fileNameTemplateStatusText);
        _fileNameTemplateHint = AppTheme.CreateText(string.Empty, 12, AppTheme.MutedBrush);
        _fileNameTemplateHint.LineHeight = 18;
        _fileNameTemplateHint.Margin = new Thickness(0, 8, 0, 0);
        for (int i = 0; i < _fileNamePreviewTexts.Length; i++)
        {
            _fileNamePreviewTexts[i] = new TextBlock
            {
                FontFamily = new FontFamily("Consolas, Cascadia Mono, Courier New, Microsoft YaHei UI"),
                FontSize = 12,
                Foreground = AppTheme.TextBrush,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
        }

        // ---- 功能开关页控件 ----
        _autostartBox = CreateCheckBox(Loc.T("开机自启"), autostartEnabledActual);
        _magnifierBox = CreateCheckBox(Loc.T("启用放大镜"), current.Magnifier);
        _snapBox = CreateCheckBox(Loc.T("启用边缘吸附"), current.Snap);
        _includeCursorBox = CreateCheckBox(Loc.T("截图时包含鼠标指针"), current.IncludeCursor);
        _hidePinsBox = CreateCheckBox(Loc.T("截图时隐藏贴图"), current.HidePinsOnCapture);
        _historyEnabledBox = CreateCheckBox(Loc.T("记录截图历史"), current.HistoryEnabled);
        _copyOnSaveBox = CreateCheckBox(Loc.T("保存时同时复制到剪贴板"), current.CopyOnSave);
        _autoSaveOnCopyBox = CreateCheckBox(Loc.T("复制时自动保存到保存目录"), current.AutoSaveOnCopy);
        _restorePinsOnStartupBox = CreateCheckBox(Loc.T("启动时恢复上次的贴图"), current.RestorePinsOnStartup);
        _thresholdBox = CreateTextBox(Loc.T("吸附阈值"));
        _thresholdBox.Width = 42;
        _thresholdBox.Height = 30;
        _thresholdBox.MaxLength = 3;
        _thresholdBox.FontSize = 13;
        _thresholdBox.FontWeight = FontWeights.SemiBold;
        _thresholdBox.TextAlignment = TextAlignment.Center;
        _thresholdBox.HorizontalContentAlignment = HorizontalAlignment.Center;
        _thresholdBox.BorderThickness = new Thickness(0);
        _thresholdBox.Background = Brushes.Transparent;
        _thresholdBox.Padding = new Thickness(0);
        _thresholdBox.Text = current.SnapThresholdPx.ToString(CultureInfo.InvariantCulture);

        _thresholdMinusButton = CreateStepperButton("−", Loc.T("减少吸附阈值"), () => AdjustThreshold(-1));
        _thresholdPlusButton = CreateStepperButton("+", Loc.T("增加吸附阈值"), () => AdjustThreshold(1));
        _snapBox.Checked += (_, _) => UpdateThresholdEnabled();
        _snapBox.Unchecked += (_, _) => UpdateThresholdEnabled();
        UpdateThresholdEnabled();

        // ---- 界面与外观页控件 ----
        foreach (AppThemeMode mode in AppThemeModes.All)
        {
            string label = AppThemeModes.GetDisplayName(mode);
            double width = mode == AppThemeMode.System ? 104 : 74;
            Button themeButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, width, 34);
            AutomationProperties.SetName(themeButton, Loc.F($"外观主题 {label}"));
            AppTheme.SetToolTip(themeButton, mode switch
            {
                AppThemeMode.Light => Loc.T("浅色：默认风格 A"),
                AppThemeMode.Dark => Loc.T("深色：深色配色（保留蓝青强调色）"),
                _ => Loc.T("跟随系统：读取 Windows 应用深浅色设置并随系统变化自动切换"),
            });
            AppThemeMode capturedMode = mode;
            themeButton.Click += (_, _) => SelectThemeMode(capturedMode);
            _themeButtons[mode] = themeButton;
        }

        UpdateThemeButtonVisuals();
        foreach (UiLanguage language in UiLanguages.All)
        {
            string label = UiLanguages.GetNativeDisplayName(language);
            Button languageButton = AppTheme.CreateButton(label, AppButtonKind.Secondary, 92, 34);
            AutomationProperties.SetName(languageButton, Loc.P($"界面语言 {label}", $"Language {label}"));
            AppTheme.SetToolTip(languageButton, language == UiLanguage.ZhCn
                ? Loc.P("简体中文界面（默认）", "Simplified Chinese interface (default)")
                : Loc.P("English 界面", "English interface"));
            UiLanguage capturedLanguage = language;
            languageButton.Click += (_, _) => SelectUiLanguage(capturedLanguage);
            _uiLanguageButtons[language] = languageButton;
        }

        UpdateUiLanguageButtonVisuals();
        _toolbarLabelsBox = CreateCheckBox(Loc.T("工具栏显示文字标签"), current.ToolbarLabels);

        _fontBox = new TextBox
        {
            Height = 34,
            MaxLength = AppSettings.MaxUiFontLength,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontSize = 13,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        AppTheme.StyleTextBox(_fontBox);
        _fontBox.Background = Brushes.Transparent;
        _fontBox.BorderThickness = new Thickness(0);
        _fontBox.Padding = new Thickness(0);
        _fontBox.FontSize = 13;
        _fontBox.Text = current.UiFont;
        AutomationProperties.SetName(_fontBox, Loc.T("界面字体选择框"));
        AppTheme.SetToolTip(_fontBox, Loc.T("输入字体名称筛选，或点击右侧按钮选择本机已安装字体"));

        _fontDropButton = new Button
        {
            Width = 30,
            Height = 32,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Content = AppTheme.CreateIcon("M2.5 4.5 L6 8 L9.5 4.5", 13, AppTheme.MutedBrush, 1.6),
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            Template = BuildFlatIconButtonTemplate(),
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(_fontDropButton, Loc.T("展开字体列表"));
        AppTheme.SetToolTip(_fontDropButton, Loc.T("显示本机已安装字体列表"));
        _fontDropButton.Click += (_, _) => ToggleFontPopup();

        _fontStatusPill = CreateStatusPill(out _fontStatusDot, out _fontHint);
        _fontHint.TextWrapping = TextWrapping.NoWrap;

        _fontPreviewText = new TextBlock
        {
            Text = Loc.T("便捷截屏小工具 · 字体预览 Aa 0123 你好世界"),
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        var fontPreviewHint = new TextBlock
        {
            Text = Loc.T("列表里每个字体都用自身字形显示预览，可输入名称筛选；默认等线，本机缺失时自动回退并提示。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 11,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 2, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        };
        var fontPreviewStack = new StackPanel();
        fontPreviewStack.Children.Add(_fontPreviewText);
        fontPreviewStack.Children.Add(fontPreviewHint);
        _fontPreviewBorder = new Border
        {
            Background = AppTheme.FontPreviewGradientBrush,
            BorderBrush = AppTheme.PreviewBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(15, 12, 15, 11),
            Margin = new Thickness(0, 10, 0, 0),
            Child = fontPreviewStack,
            SnapsToDevicePixels = true,
        };

        _fontList = new ListBox
        {
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            MaxHeight = 250,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            FocusVisualStyle = null,
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(_fontList, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(_fontList, ScrollBarVisibility.Auto);
        AutomationProperties.SetName(_fontList, Loc.T("界面字体列表"));
        _fontList.KeyDown += OnFontListKeyDown;
        AppTheme.ApplyThemedScrollBars(_fontList);

        _fontPopup = new Popup
        {
            PlacementTarget = _fontBox,
            Placement = PlacementMode.Bottom,
            VerticalOffset = 4,
            StaysOpen = false,
            AllowsTransparency = true,
            PopupAnimation = PopupAnimation.Fade,
        };
        _fontPopup.Child = new Border
        {
            Width = 330,
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(4),
            Effect = AppTheme.PopupShadow,
            Child = _fontList,
        };

        // ---- 底部操作区 ----
        _errorText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            Foreground = AppTheme.DangerBrush,
            FontWeight = FontWeights.Bold,
            FontSize = 12.5,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19,
            Margin = new Thickness(0, 0, 0, 6),
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(_errorText, Loc.T("设置错误信息"));

        _saveButton = AppTheme.CreateButton(Loc.T("保存"), AppButtonKind.Primary, 88, 36);
        _saveButton.IsDefault = true;
        _saveButton.Padding = new Thickness(20, 0, 20, 0);
        AutomationProperties.SetName(_saveButton, Loc.T("保存设置"));
        _saveButton.Click += (_, _) => OnSave();

        _cancelButton = AppTheme.CreateButton(Loc.T("取消"), AppButtonKind.Secondary, 80, 36);
        _cancelButton.IsCancel = true;
        _cancelButton.Padding = new Thickness(20, 0, 20, 0);
        _cancelButton.Margin = new Thickness(0, 0, 9, 0);
        AutomationProperties.SetName(_cancelButton, Loc.T("取消设置"));
        _cancelButton.Click += (_, _) => Close();

        _navButtons = new Button[PageMeta.Length];
        _pageViews = new UIElement[PageMeta.Length];
        _pageTitle = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 19,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
            LineHeight = 24,
        };
        _pageSubtitle = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        };
        _pageIconPath = AppTheme.CreateIcon(PageMeta[0].IconPath, 20, AppTheme.AccentBrush, 1.6);
        _pageIconTile = new Border
        {
            Width = 38,
            Height = 38,
            CornerRadius = new CornerRadius(12),
            Background = AppTheme.TileBackgroundBrush,
            Child = _pageIconPath,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        };

        // ---- v0.23 在线自动更新控件（关于页更新卡） ----
        _autoUpdateCheckBox = CreateCheckBox(Loc.T("自动检查更新"), current.AutoUpdateCheck);
        _autoUpdateCheckBox.Checked += (_, _) => RefreshUpdateStatusText();
        _autoUpdateCheckBox.Unchecked += (_, _) => RefreshUpdateStatusText();
        _updateFeedUrlBox = CreateTextBox(Loc.T("更新源输入框"));
        _updateFeedUrlBox.Height = 36;
        _updateFeedUrlBox.MaxLength = UpdateFeedRules.MaxUrlLength;
        _updateFeedUrlBox.Padding = new Thickness(10, 0, 10, 0);
        _updateFeedUrlBox.FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI");
        _updateFeedUrlBox.FontSize = 12.5;
        _updateFeedUrlBox.Text = restart?.UpdateFeedUrlText ?? UpdateFeedRules.ResolveFeedUrl(current.UpdateFeedUrl);
        AppTheme.SetToolTip(_updateFeedUrlBox, Loc.T("默认更新源为 GitHub Releases latest.json；留空或与默认地址一致时使用内置默认源，也可填写自定义 http/https 绝对地址"));
        _updateRestoreDefaultButton = AppTheme.CreateButton(Loc.T("恢复默认"), AppButtonKind.Secondary, Loc.IsEnglish ? 118 : 88, 36);
        _updateRestoreDefaultButton.Padding = new Thickness(8, 0, 8, 0);
        AutomationProperties.SetName(_updateRestoreDefaultButton, Loc.T("恢复默认更新源"));
        AppTheme.SetToolTip(_updateRestoreDefaultButton, Loc.T("恢复内置默认更新源（GitHub Releases latest.json）"));
        _updateRestoreDefaultButton.Click += (_, _) =>
        {
            _updateFeedUrlBox.Text = UpdateFeedRules.DefaultFeedUrl;
            _updateFeedUrlBox.CaretIndex = _updateFeedUrlBox.Text.Length;
            ShowError(string.Empty);
            _updateFeedUrlBox.Focus();
        };
        _updateCheckButton = AppTheme.CreateButton(Loc.T("立即检查更新"), AppButtonKind.Primary, Loc.IsEnglish ? 170 : 124, 36);
        AutomationProperties.SetName(_updateCheckButton, Loc.T("立即检查更新"));
        _updateCheckButton.IsEnabled = _checkUpdateNow is not null;
        _updateCheckButton.Click += async (_, _) => await CheckUpdateNowFromSettingsAsync();
        _updateClearSkippedButton = AppTheme.CreateButton(Loc.T("清除跳过版本"), AppButtonKind.Ghost, Loc.IsEnglish ? 142 : 108, 36);
        _updateClearSkippedButton.Padding = new Thickness(8, 0, 8, 0);
        AutomationProperties.SetName(_updateClearSkippedButton, Loc.T("清除跳过版本"));
        _updateClearSkippedButton.Click += (_, _) =>
        {
            _updateSkippedVersion = string.Empty;
            _updateStatusMessage = string.Empty;
            RefreshUpdateStatusText();
            ShowError(string.Empty);
        };
        _updateStatusText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.TextSecondaryBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 7, 0, 0),
        };
        AutomationProperties.SetAutomationId(_updateStatusText, "UpdateStatusText");
        RefreshUpdateStatusText();

        BuildLayout(current);
        Win11Window.Prepare(this, _backdropRoot, mica: false, resizeBorderThickness: 0);
        Icon = AppIcon.Get(32);

        _hotkeyBox.TextChanged += OnHotkeyTextChanged;
        _fullscreenHotkeyBox.TextChanged += OnFullscreenHotkeyTextChanged;
        _fileNameTemplateBox.TextChanged += (_, _) => UpdateFileNameTemplatePreview();
        _fontBox.TextChanged += OnFontTextChanged;
        _fontBox.PreviewKeyDown += OnFontBoxPreviewKeyDown;

        PreviewKeyDown += OnWindowPreviewKeyDown;
        Loaded += (_, _) =>
        {
            SettingsPage initialPage = restart is null || restart.PageIndex < 0 || restart.PageIndex >= PageMeta.Length
                ? SettingsPage.Hotkey
                : (SettingsPage)restart.PageIndex;
            SelectPage(initialPage, focusPrimary: false);
            RefreshKeycaps();
            RefreshFullscreenKeycaps();
            RefreshFixedRegionKeycaps();
            RefreshGifKeycaps();
            RefreshQuickKeycaps();
            _layoutRoot.Focus();
            if (restart is not null)
            {
                double[] vertical = restart.VerticalOffsets;
                double[] horizontal = restart.HorizontalOffsets;
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    for (int i = 0; i < _pageViews.Length; i++)
                    {
                        if (_pageViews[i] is ScrollViewer scroll)
                        {
                            double v = i < vertical.Length ? vertical[i] : 0;
                            double h = i < horizontal.Length ? horizontal[i] : 0;
                            if (v > 0)
                            {
                                scroll.ScrollToVerticalOffset(v);
                            }

                            if (h > 0)
                            {
                                scroll.ScrollToHorizontalOffset(h);
                            }
                        }
                    }
                }));
            }
        };
        Deactivated += (_, _) =>
        {
            if (_fontPopup.IsOpen)
            {
                _fontPopup.IsOpen = false;
            }
        };

        if (restart is not null)
        {
            if (!string.IsNullOrEmpty(restart.ThresholdText))
            {
                _thresholdBox.Text = restart.ThresholdText;
            }

            _updateStatusMessage = restart.UpdateStatusMessage;
            RefreshUpdateStatusText();
            if (!string.IsNullOrEmpty(restart.ErrorMessage))
            {
                ShowError(restart.ErrorMessage);
            }
        }

        UpdateFontPreview();
        UpdateFileNameTemplatePreview();
        RefreshFullscreenKeycaps();
        RefreshFixedRegionKeycaps();
        RefreshGifKeycaps();
        RefreshQuickKeycaps();
        UpdateGifHotkeyInputVisibility();
        ValidateAllHotkeys();
    }

    // ------------------------------------------------------------------ 布局（风格 A）

    private void BuildLayout(AppSettings current)
    {
        var layout = new Grid { Focusable = true, FocusVisualStyle = null };
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Win11Window.TitleBarHeight) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _layoutRoot = layout;

        Grid titleBar = Win11Window.CreateTitleBar(this, Title, Loc.T("关闭设置窗口"));
        Grid.SetRow(titleBar, 0);
        layout.Children.Add(titleBar);

        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(NavWidthDip) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // 左侧导航：仅「首选项」小标 + 5 个导航项 + 底部版本/作者胶囊；无品牌标题块，无选中左侧竖条。
        var navGrid = new Grid { Margin = new Thickness(12, 14, 12, 12) };
        navGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        navGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        navGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var navCaption = new TextBlock
        {
            Text = Loc.T("首选项"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 10.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(10, 4, 10, 8),
        };
        Grid.SetRow(navCaption, 0);
        navGrid.Children.Add(navCaption);

        var navItems = new StackPanel { Margin = new Thickness(0, 0, 0, 0) };
        for (int i = 0; i < PageMeta.Length; i++)
        {
            navItems.Children.Add(CreateNavButton(i, PageMeta[i].NavName, PageMeta[i].IconPath));
        }

        Grid.SetRow(navItems, 1);
        navGrid.Children.Add(navItems);

        string version = GetVersion();
        var versionPill = new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 2, 9, 3),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(8, 8, 8, 2),
            Child = new TextBlock
            {
                Text = Loc.F($"v{version} · 作者 {AppBrand.Author}"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.ChipForegroundBrush,
                TextWrapping = TextWrapping.NoWrap,
            },
        };
        AutomationProperties.SetName(versionPill, Loc.F($"版本 {version} · 作者 {AppBrand.Author}"));
        Grid.SetRow(versionPill, 2);
        navGrid.Children.Add(versionPill);

        var sideBorder = new Border
        {
            Background = AppTheme.SidebarBackgroundBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(0, 0, 1, 0),
            Child = navGrid,
        };
        Grid.SetColumn(sideBorder, 0);
        body.Children.Add(sideBorder);

        // 右侧主区：页头 + 可滚动页面 + 固定底部操作栏。
        var main = new Grid();
        main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 16, 24, 10) };
        header.Children.Add(_pageIconTile);
        var headerText = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        headerText.Children.Add(_pageTitle);
        headerText.Children.Add(_pageSubtitle);
        header.Children.Add(headerText);
        Grid.SetRow(header, 0);
        main.Children.Add(header);

        var pageHost = new Grid();
        _pageViews[0] = CreatePageScroll(BuildHotkeyPage());
        _pageViews[1] = CreatePageScroll(BuildSavePage());
        _pageViews[2] = CreatePageScroll(BuildSwitchesPage());
        _pageViews[3] = CreatePageScroll(BuildAppearancePage());
        _pageViews[4] = CreatePageScroll(BuildAboutPage());
        for (int i = 0; i < _pageViews.Length; i++)
        {
            _pageViews[i].Visibility = i == 0 ? Visibility.Visible : Visibility.Collapsed;
            pageHost.Children.Add(_pageViews[i]);
        }

        Grid.SetRow(pageHost, 1);
        main.Children.Add(pageHost);

        var footerBorder = new Border
        {
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(24, 10, 24, 14),
        };
        var footer = new StackPanel();
        footer.Children.Add(_errorText);
        var footerRow = new Grid();
        footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var footerHint = new TextBlock
        {
            Text = Loc.T("修改后点「保存」统一生效；切换左侧栏目不会丢失未保存的修改"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 12, 0),
        };
        Grid.SetColumn(footerHint, 0);
        footerRow.Children.Add(footerHint);
        var buttonRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttonRow.Children.Add(_cancelButton);
        buttonRow.Children.Add(_saveButton);
        Grid.SetColumn(buttonRow, 1);
        footerRow.Children.Add(buttonRow);
        footer.Children.Add(footerRow);
        footerBorder.Child = footer;
        Grid.SetRow(footerBorder, 2);
        main.Children.Add(footerBorder);

        Grid.SetColumn(main, 1);
        body.Children.Add(main);
        Grid.SetRow(body, 1);
        layout.Children.Add(body);

        _backdropRoot = AppTheme.CreateStyleABackdrop(layout);
        Content = _backdropRoot;
    }

    private Button CreateNavButton(int index, string automationName, string iconPath)
    {
        Button button = AppTheme.CreateNavigationButton(PageMeta[index].Title, iconPath, automationName);
        button.Click += (_, _) =>
        {
            if (_recording)
            {
                StopRecording(restoreOriginal: false);
            }

            SelectPage((SettingsPage)index, focusPrimary: false);
        };
        _navButtons[index] = button;
        return button;
    }

    private static ScrollViewer CreatePageScroll(UIElement content)
    {
        var host = new StackPanel { Margin = new Thickness(2, 0, 8, 6) };
        host.Children.Add(content);
        return new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
            Padding = new Thickness(24, 0, 16, 4),
            Content = host,
        };
    }

    private UIElement BuildHotkeyPage()
    {
        // 当前热键卡片：状态只在卡片右上角胶囊一处显示（正常绿色 / 占用红色 + 警示条 + 禁用保存）。
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var cardTitle = CreateCardTitle(Loc.T("当前热键"));
        Grid.SetColumn(cardTitle, 0);
        header.Children.Add(cardTitle);
        Grid.SetColumn(_hotkeyStatusPill, 1);
        header.Children.Add(_hotkeyStatusPill);

        var keyRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        keyRow.Children.Add(_hotkeyHost);
        _recordButton.Margin = new Thickness(8, 0, 0, 0);
        keyRow.Children.Add(_recordButton);

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(keyRow);
        stack.Children.Add(_hotkeyWarningBorder);
        stack.Children.Add(CreateHint(
            Loc.T("输入或录制新热键时立即检测占用；被占用或格式无效时红色提醒并禁止保存，原热键保持不变。保存时若注册失败也会回滚并提示。支持 Ctrl / Alt / Shift / Win 与主键组合，录制时按 Esc 取消。"),
            marginTop: 8));

        var card1 = AppTheme.CreateCard(stack, padding: 16, marginBottom: 11);

        // v0.14 全屏截图热键卡片（默认 Ctrl+Alt+A；可录制/修改/留空禁用；独立占用探测与冲突校验）
        var fullscreenHeader = new Grid();
        fullscreenHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fullscreenHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var fullscreenTitle = CreateCardTitle(Loc.T("全屏截图热键"));
        Grid.SetColumn(fullscreenTitle, 0);
        fullscreenHeader.Children.Add(fullscreenTitle);
        Grid.SetColumn(_fullscreenStatusPill, 1);
        fullscreenHeader.Children.Add(_fullscreenStatusPill);

        var fullscreenKeyRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        fullscreenKeyRow.Children.Add(_fullscreenHotkeyHost);
        _fullscreenRecordButton.Margin = new Thickness(8, 0, 0, 0);
        fullscreenKeyRow.Children.Add(_fullscreenRecordButton);
        _fullscreenClearButton.Margin = new Thickness(6, 0, 0, 0);
        fullscreenKeyRow.Children.Add(_fullscreenClearButton);

        var fullscreenStack = new StackPanel();
        fullscreenStack.Children.Add(fullscreenHeader);
        fullscreenStack.Children.Add(fullscreenKeyRow);
        fullscreenStack.Children.Add(_fullscreenWarningBorder);
        fullscreenStack.Children.Add(CreateHint(
            Loc.T("默认 Ctrl+Alt+A：按下后立即捕获光标所在显示器整屏并复制到剪贴板（不打开覆盖层）；留空表示禁用。输入或录制时实时检测占用与冲突，保存时若注册失败会回滚并提示。"),
            marginTop: 8));
        var fullscreenCard = AppTheme.CreateCard(fullscreenStack, padding: 12, marginBottom: 8);
        AutomationProperties.SetName(fullscreenCard, Loc.T("全屏截图热键卡片"));

        // v0.16 固定区域截图卡片（当前固定区域 + 框选/清除 + 固定区域热键）
        var fixedHeader = new Grid();
        fixedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fixedHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var fixedTitle = CreateCardTitle(Loc.T("固定区域截图"));
        AutomationProperties.SetName(fixedTitle, Loc.T("设置项标题 固定区域截图"));
        Grid.SetColumn(fixedTitle, 0);
        fixedHeader.Children.Add(fixedTitle);
        Grid.SetColumn(_fixedRegionStatusPill, 1);
        fixedHeader.Children.Add(_fixedRegionStatusPill);

        var fixedValueRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        _fixedRegionValueText.Margin = new Thickness(0, 0, 10, 0);
        fixedValueRow.Children.Add(_fixedRegionValueText);
        _pickFixedRegionButton.Margin = new Thickness(0, 0, 6, 0);
        fixedValueRow.Children.Add(_pickFixedRegionButton);
        fixedValueRow.Children.Add(_clearFixedRegionButton);

        var fixedKeyRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        fixedKeyRow.Children.Add(_fixedRegionHotkeyHost);
        _fixedRegionRecordButton.Margin = new Thickness(8, 0, 0, 0);
        fixedKeyRow.Children.Add(_fixedRegionRecordButton);
        _fixedRegionClearButton.Margin = new Thickness(6, 0, 0, 0);
        fixedKeyRow.Children.Add(_fixedRegionClearButton);

        var fixedStack = new StackPanel();
        fixedStack.Children.Add(fixedHeader);
        fixedStack.Children.Add(fixedValueRow);
        fixedStack.Children.Add(fixedKeyRow);
        fixedStack.Children.Add(_fixedRegionWarningBorder);
        fixedStack.Children.Add(CreateHint(
            Loc.T("点击“框选固定区域…”打开覆盖层，拖拽或点击窗口选择（仅矩形），方向键微调，Enter 确认、Esc 取消；热键默认 Ctrl+Alt+F（可录制/修改/留空禁用）。按下热键直接捕获该区域并复制（含延时/指针/隐藏贴图/水印/历史/自动保存），不打开覆盖层。"),
            marginTop: 8));
        var fixedCard = AppTheme.CreateCard(fixedStack, padding: 12, marginBottom: 8);
        AutomationProperties.SetName(fixedCard, Loc.T("固定区域截图卡片"));

        // v0.22 GIF 录屏卡片（热键 + 帧率/最长时长/输出缩放）
        var gifHeader = new Grid();
        gifHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        gifHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var gifTitle = CreateCardTitle(Loc.T("GIF 录屏"));
        AutomationProperties.SetName(gifTitle, Loc.T("设置项标题 GIF 录屏"));
        Grid.SetColumn(gifTitle, 0);
        gifHeader.Children.Add(gifTitle);
        Grid.SetColumn(_gifStatusPill, 1);
        gifHeader.Children.Add(_gifStatusPill);

        var gifKeyRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        gifKeyRow.Children.Add(_gifHotkeyHost);
        _gifRecordButton.Margin = new Thickness(8, 0, 0, 0);
        gifKeyRow.Children.Add(_gifRecordButton);
        _gifClearButton.Margin = new Thickness(6, 0, 0, 0);
        gifKeyRow.Children.Add(_gifClearButton);

        var gifStack = new StackPanel();
        gifStack.Children.Add(gifHeader);
        gifStack.Children.Add(gifKeyRow);
        gifStack.Children.Add(_gifWarningBorder);

        var gifFpsRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button button in _gifFpsButtons.Values)
        {
            gifFpsRow.Children.Add(button);
        }

        AddSegmentedRow(gifStack, "M2 3 H14 V13 H2 Z M5 7.5 L7.2 9.7 L11 5.5",
            Loc.T("帧率"), Loc.T("设置项标题 GIF 帧率"),
            Loc.T("录制帧率：5 / 10（默认）/ 15 fps；按实际抓帧时间戳写入 GIF 帧时长（厘秒精度）。"),
            gifFpsRow);

        var gifSecondsRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button button in _gifMaxSecondsButtons.Values)
        {
            gifSecondsRow.Children.Add(button);
        }

        AddSegmentedRow(gifStack, "M8 2.2 A5.8 5.8 0 1 1 7.99 2.2 Z M8 5 V8.2 L10.2 9.5",
            Loc.T("最长时长"), Loc.T("设置项标题 GIF 最长时长"),
            Loc.T("单次最长录制时长：10 / 30（默认）/ 60 秒；达到后自动停止并保存（仍受 300 帧 / 约 300MB 内存上限保护）。"),
            gifSecondsRow);

        var gifScaleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button button in _gifScaleButtons.Values)
        {
            gifScaleRow.Children.Add(button);
        }

        AddSegmentedRow(gifStack, "M2.5 2.5 H13.5 V13.5 H2.5 Z M5.2 5.2 H8 V8 H5.2 Z M10.8 10.8 H13.2 V13.2 H10.8 Z",
            Loc.T("输出缩放"), Loc.T("设置项标题 GIF 输出缩放"),
            Loc.T("输出尺寸缩放：原始 100%（默认）/ 75% / 50%；按整数像素计算，缩小可显著减小 GIF 体积。"),
            gifScaleRow);

        gifStack.Children.Add(CreateHint(
            Loc.T("默认 Ctrl+Alt+G：按下后进入选区选择录制区域（复用覆盖层：拖拽框选、单击选窗、方向键微移/调整），选区确定后按 Enter 开始录制（开始前按现有延时截图设置倒计时）；录制中再次按热键或点击 HUD「停止并保存」保存 GIF，取消不保存。留空表示禁用；输入或录制时实时检测占用与冲突，保存时若注册失败会回滚并提示。"),
            marginTop: 8));
        var gifCard = AppTheme.CreateCard(gifStack, padding: 12, marginBottom: 8);
        AutomationProperties.SetName(gifCard, Loc.T("GIF 录屏卡片"));

        // v0.14 延时截图卡片（无延时 / 3 秒 / 5 秒 / 10 秒；与标题同行以便首屏直接可见）
        var delayHeader = new Grid();
        delayHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        delayHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var delayTitle = CreateCardTitle(Loc.T("延时截图"));
        AutomationProperties.SetName(delayTitle, Loc.T("设置项标题 延时截图"));
        Grid.SetColumn(delayTitle, 0);
        delayHeader.Children.Add(delayTitle);
        var delayRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(delayRow, Loc.T("延时截图"));
        foreach (Button delayButton in _delayButtons.Values)
        {
            delayButton.Margin = new Thickness(6, 0, 0, 0);
            delayRow.Children.Add(delayButton);
        }

        Grid.SetColumn(delayRow, 1);
        delayHeader.Children.Add(delayRow);
        var delayStack = new StackPanel();
        delayStack.Children.Add(delayHeader);
        delayStack.Children.Add(CreateHint(
            Loc.T("触发截图或全屏截图热键前先显示顶部居中倒计时胶囊（不抢焦点、可继续操作目标界面），倒计时结束才冻结画面；期间按 Esc 或右键取消。"),
            marginTop: 6));
        var delayCard = AppTheme.CreateCard(delayStack, padding: 12, marginBottom: 8);
        AutomationProperties.SetName(delayCard, Loc.T("延时截图卡片"));

        // 快捷键速查卡片（含新增 G 多边形等最终快捷键）
        var quickStack = new StackPanel();
        quickStack.Children.Add(CreateCardTitle(Loc.T("快捷键速查")));
        var grid = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var left = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        var right = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
        left.Children.Add(CreateQuickRefRow(new[] { "Enter" }, Loc.T("完成并复制到剪贴板")));
        left.Children.Add(CreateQuickRefRow(new[] { "Ctrl", "Z" }, Loc.T("撤销标注（Ctrl+Y 重做）")));
        left.Children.Add(CreateQuickRefRow(new[] { "L" }, Loc.T("长截图（滚动拼接）")));
        left.Children.Add(CreateQuickRefRow(new[] { "O" }, Loc.T("提取文字（OCR）")));
        left.Children.Add(CreateQuickRefRow(new[] { "M" }, Loc.T("自动打码敏感信息")));
        left.Children.Add(CreateQuickRefRow(new[] { "G" }, Loc.T("多边形截图")));
        right.Children.Add(CreateQuickRefRow(new[] { "Ctrl", "S" }, Loc.T("保存（当前格式）")));
        right.Children.Add(CreateQuickRefRow(new[] { "C" }, Loc.T("复制光标像素色值")));
        right.Children.Add(CreateQuickRefRow(new[] { "P" }, Loc.T("贴图置顶")));
        right.Children.Add(CreateQuickRefRow(new[] { "Backspace" }, Loc.T("多边形撤销上一顶点")));
        right.Children.Add(CreateQuickRefRow(new[] { "Esc" }, Loc.T("取消截图")));
        right.Children.Add(CreateQuickRefRow(new[] { "Ctrl", "Alt", "G" }, Loc.T("GIF 录屏")));
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 1);
        grid.Children.Add(left);
        grid.Children.Add(right);
        quickStack.Children.Add(grid);
        var card2 = AppTheme.CreateCard(quickStack, padding: 16, marginBottom: 0);
        AutomationProperties.SetName(card2, Loc.T("快捷键速查"));

        var page = new StackPanel();
        page.Children.Add(card1);
        page.Children.Add(fullscreenCard);
        page.Children.Add(fixedCard);
        page.Children.Add(gifCard);
        page.Children.Add(BuildQuickHotkeyCard());
        page.Children.Add(delayCard);
        page.Children.Add(card2);
        return page;
    }

    private UIElement BuildQuickHotkeyCard()
    {
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = CreateCardTitle(Loc.T("快捷动作热键"));
        AutomationProperties.SetName(title, Loc.T("设置项标题 快捷动作热键"));
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        var badge = new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 2, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = "S / P / O",
                FontFamily = new FontFamily("Consolas, Cascadia Mono, Courier New"),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.ChipForegroundBrush,
            },
        };
        Grid.SetColumn(badge, 1);
        header.Children.Add(badge);

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(CreateHint(
            Loc.T("默认 Ctrl+Alt+S 截图并保存 / Ctrl+Alt+P 截图并贴图 / Ctrl+Alt+O 截图并 OCR；按下后立即捕获光标所在显示器整屏（遵循延时、包含指针、隐藏贴图），不打开覆盖层。截图并保存按当前保存格式/质量/保存目录/文件名模板直接保存并气泡提示路径；截图并贴图在原位置创建贴图；截图并 OCR 对截图运行 OCR 并打开结果面板。六个热键两两不得重复，留空禁用；录制时按 Esc 取消。"),
            marginTop: 4,
            marginBottom: 0));

        for (int i = 0; i < _quickRows.Length; i++)
        {
            QuickHotkeyRow row = _quickRows[i];
            var line = new Grid { Margin = new Thickness(0, 9, 0, 0) };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Loc.IsEnglish ? 122 : 88) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var label = new TextBlock
            {
                Text = row.CommandName,
                FontFamily = AppTheme.FontFamily,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AppTheme.TextBrush,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(label, 0);
            line.Children.Add(label);

            Grid.SetColumn(row.Host, 1);
            line.Children.Add(row.Host);

            row.RecordButton.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(row.RecordButton, 2);
            line.Children.Add(row.RecordButton);

            row.ClearButton.Margin = new Thickness(6, 0, 0, 0);
            Grid.SetColumn(row.ClearButton, 3);
            line.Children.Add(row.ClearButton);

            row.StatusPill.HorizontalAlignment = HorizontalAlignment.Right;
            row.StatusPill.VerticalAlignment = VerticalAlignment.Center;
            row.StatusPill.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(row.StatusPill, 4);
            line.Children.Add(row.StatusPill);

            var rowStack = new StackPanel();
            rowStack.Children.Add(line);
            rowStack.Children.Add(row.WarningBorder);
            AutomationProperties.SetName(rowStack, Loc.F($"{row.CommandName}快捷动作热键行"));
            stack.Children.Add(rowStack);
        }

        var quickCard = AppTheme.CreateCard(stack, padding: 12, marginBottom: 8);
        AutomationProperties.SetName(quickCard, Loc.T("快捷动作热键卡片"));
        return quickCard;
    }

    private UIElement BuildSavePage()
    {
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = CreateCardTitle(Loc.T("保存目录"));
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        Grid.SetColumn(_saveDirStatusPill, 1);
        header.Children.Add(_saveDirStatusPill);

        var dirRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        dirRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var inputHost = new Grid { Margin = new Thickness(0, 0, 8, 0) };
        var folderIcon = AppTheme.CreateIcon("M1.8 4.5 A1 1 0 0 1 2.8 3.5 H5.8 L7.2 5 H13.2 A1 1 0 0 1 14.2 6 V11.8 A1 1 0 0 1 13.2 12.8 H2.8 A1 1 0 0 1 1.8 11.8 Z", 16, AppTheme.MutedBrush, 1.5);
        folderIcon.HorizontalAlignment = HorizontalAlignment.Left;
        folderIcon.VerticalAlignment = VerticalAlignment.Center;
        folderIcon.Margin = new Thickness(11, 0, 0, 0);
        folderIcon.IsHitTestVisible = false;
        inputHost.Children.Add(_saveDirBox);
        inputHost.Children.Add(folderIcon);
        Grid.SetColumn(inputHost, 0);
        dirRow.Children.Add(inputHost);

        Button browse = AppTheme.CreateButton(Loc.T("更改…"), AppButtonKind.Secondary, 78, 36);
        browse.Padding = new Thickness(8, 0, 8, 0);
        browse.Margin = new Thickness(0, 0, 6, 0);
        AutomationProperties.SetName(browse, Loc.T("更改保存目录"));
        browse.Click += (_, _) => BrowseSaveDirectory();
        Grid.SetColumn(browse, 1);
        dirRow.Children.Add(browse);

        Button reset = AppTheme.CreateButton(Loc.T("恢复默认"), AppButtonKind.Ghost, Loc.IsEnglish ? 124 : 88, 36);
        reset.Padding = new Thickness(8, 0, 8, 0);
        AutomationProperties.SetName(reset, Loc.T("恢复默认目录"));
        reset.Click += (_, _) => _saveDirBox.Text = string.Empty;
        Grid.SetColumn(reset, 2);
        dirRow.Children.Add(reset);

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(dirRow);
        stack.Children.Add(_saveDirInfo);
        stack.Children.Add(CreateHint(Loc.T("更改… 选择文件夹；恢复默认清空自定义目录。保存后立即用于后续截图、长截图与贴图另存为、自动保存及快捷动作。"), marginTop: 8));
        var card1 = AppTheme.CreateCard(stack, padding: 16, marginBottom: 11);

        // v0.18 保存格式与图片质量卡片（PNG 默认无损 / JPG / WebP；质量低 65 / 中 80 / 高 92）
        var formatStack = new StackPanel();
        var formatHeader = new Grid();
        formatHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        formatHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var formatTitle = CreateCardTitle(Loc.T("保存格式与图片质量"));
        AutomationProperties.SetName(formatTitle, Loc.T("设置项标题 保存格式与图片质量"));
        Grid.SetColumn(formatTitle, 0);
        formatHeader.Children.Add(formatTitle);
        var formatBadge = new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 2, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = "PNG / JPG / WebP",
                FontFamily = new FontFamily("Consolas, Cascadia Mono, Courier New"),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.ChipForegroundBrush,
            },
        };
        Grid.SetColumn(formatBadge, 1);
        formatHeader.Children.Add(formatBadge);
        formatStack.Children.Add(formatHeader);

        var formatRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) };
        formatRow.Children.Add(new TextBlock
        {
            Text = Loc.T("保存格式"),
            Width = Loc.IsEnglish ? 96 : 68,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        });
        foreach (Button formatButton in _saveFormatButtons.Values)
        {
            formatButton.Margin = new Thickness(6, 0, 0, 0);
            formatRow.Children.Add(formatButton);
        }

        formatStack.Children.Add(formatRow);
        formatStack.Children.Add(_saveFormatHint);

        var qualityRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
        qualityRow.Children.Add(new TextBlock
        {
            Text = Loc.T("图片质量"),
            Width = Loc.IsEnglish ? 96 : 68,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        });
        foreach (Button qualityButton in _imageQualityButtons.Values)
        {
            qualityButton.Margin = new Thickness(6, 0, 0, 0);
            qualityRow.Children.Add(qualityButton);
        }

        formatStack.Children.Add(qualityRow);
        formatStack.Children.Add(_imageQualityHint);
        formatStack.Children.Add(CreateHint(Loc.T("PNG 默认无损；JPG 含透明像素时合成到白色背景；WebP 保留透明通道。历史记录固定保存 PNG 副本，剪贴板始终复制位图/PNG，不受保存格式影响。"), marginTop: 6, marginBottom: 0));
        var formatCard = AppTheme.CreateCard(formatStack, padding: 14, marginBottom: 11);
        AutomationProperties.SetName(formatCard, Loc.T("保存格式与图片质量卡片"));

        // v0.8 截图文件命名格式卡片（实时预览截图/长截图/贴图三种默认文件名）
        var templateHeader = new Grid();
        templateHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        templateHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var templateTitle = CreateCardTitle(Loc.T("截图文件命名格式"));
        Grid.SetColumn(templateTitle, 0);
        templateHeader.Children.Add(templateTitle);
        Grid.SetColumn(_fileNameTemplateStatusPill, 1);
        templateHeader.Children.Add(_fileNameTemplateStatusPill);

        var templateRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        templateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        templateRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var templateHost = new Grid { Margin = new Thickness(0, 0, 6, 0) };
        var templateIcon = AppTheme.CreateIcon("M2 4.5 A1 1 0 0 1 3 3.5 H6 L7.4 5 H13 A1 1 0 0 1 14 6 V12 A1 1 0 0 1 13 13 H3 A1 1 0 0 1 2 12 Z M6.5 8.5 H11.5", 15, AppTheme.MutedBrush, 1.5);
        templateIcon.HorizontalAlignment = HorizontalAlignment.Left;
        templateIcon.VerticalAlignment = VerticalAlignment.Center;
        templateIcon.Margin = new Thickness(11, 0, 0, 0);
        templateIcon.IsHitTestVisible = false;
        _fileNameTemplateBox.Padding = new Thickness(32, 0, 11, 0);
        templateHost.Children.Add(_fileNameTemplateBox);
        templateHost.Children.Add(templateIcon);
        Grid.SetColumn(templateHost, 0);
        templateRow.Children.Add(templateHost);
        Grid.SetColumn(_fileNameTemplateResetButton, 1);
        templateRow.Children.Add(_fileNameTemplateResetButton);

        var templateStack = new StackPanel();
        templateStack.Children.Add(templateHeader);
        templateStack.Children.Add(templateRow);
        templateStack.Children.Add(_fileNameTemplateHint);
        templateStack.Children.Add(CreateHint(Loc.T("占位符：{type}（截图/长截图/贴图）、{yyyy} {MM} {dd} {HH} {mm} {ss}、{yyyyMMdd}、{HHmmss}、{seq}（流水号）、{w}/{h}（输出宽/高，物理像素；长截图=最终长图尺寸、贴图=贴图图像尺寸）、{window}/{app}（关联窗口标题/进程名；贴图与无关联窗口为空；非法字符/控制字符替换为 _、去首尾空白、截断 64 字符）。扩展名自动跟随保存格式（.png/.jpg/.webp，模板中写死的旧图片扩展名自动替换）。禁止 \\ / : * ? \" < > |、空/仅点号空格、超长（120）或未知占位符（保存时拒绝；旧配置非法回退默认）。"), marginTop: 4, marginBottom: 0));

        var previewStack = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
        string[] previewLabels = { Loc.T("截图"), Loc.T("长截图"), Loc.T("贴图") };
        for (int i = 0; i < previewLabels.Length; i++)
        {
            var previewRow = new Grid { Margin = new Thickness(0, 1, 0, 1) };
            previewRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Loc.IsEnglish ? 96 : 58) });
            previewRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var chip = new Border
            {
                Background = AppTheme.ChipBackgroundBrush,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 2, 7, 3),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = previewLabels[i],
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.ChipForegroundBrush,
                },
            };
            Grid.SetColumn(chip, 0);
            previewRow.Children.Add(chip);
            Grid.SetColumn(_fileNamePreviewTexts[i], 1);
            previewRow.Children.Add(_fileNamePreviewTexts[i]);
            previewStack.Children.Add(previewRow);
        }

        templateStack.Children.Add(new Border { Height = 1, Background = AppTheme.BorderBrush, Margin = new Thickness(0, 6, 0, 4) });
        templateStack.Children.Add(previewStack);
        templateStack.Children.Add(CreateHint(Loc.T("上行为实时预览（示例尺寸：截图 1920×1080、长截图 1080×2400、贴图 800×600；截图/长截图示例窗口“示例窗口 / 示例应用”，贴图无关联窗口）；实际文件名取打开另存为/直接保存时的本地时间、真实尺寸、关联窗口与下一个流水号，取消对话框会留在覆盖层继续编辑。"), marginTop: 4, marginBottom: 0));
        var card2 = AppTheme.CreateCard(templateStack, padding: 14, marginBottom: 0);

        var page = new StackPanel();
        page.Children.Add(card1);
        page.Children.Add(formatCard);
        page.Children.Add(card2);
        return page;
    }

    private UIElement BuildSwitchesPage()
    {
        var stack = new StackPanel { Margin = new Thickness(0, -2, 0, -2) };
        AddSwitchRow(stack, "M8 2 V7.5 M4.6 4.2 A5.2 5.2 0 1 0 11.4 4.2", Loc.T("开机自启"), Loc.T("静默常驻托盘"),
            Loc.T("写入当前用户启动项（HKCU\\...\\Run\\XhaiScreenCapture），登录后带 --autostart 静默常驻托盘；关闭时仅删除本应用的值。"), _autostartBox);
        AddSeparator(stack);
        AddSwitchRow(stack, "M7 2.6 A4.4 4.4 0 1 1 6.99 2.6 Z M10.4 10.4 L14 14", Loc.T("显示放大镜"), null,
            Loc.T("光标旁显示 15×15 像素放大镜；关闭后取色仍可按 C 使用。"), _magnifierBox);
        AddSeparator(stack);
        AddSwitchRow(stack, "M6 2 H2 V6 M10 2 H14 V6 M14 10 V14 H10 M6 14 H2 V10 M5.6 5.6 H10.4 V10.4 H5.6 Z", Loc.T("边缘与窗口吸附"), null,
            Loc.T("拖拽或调整选区时自动吸附显示器边界与可见窗口边框；按住 Alt 临时禁用。"), _snapBox);
        AddSeparator(stack);

        // 吸附阈值步进器行
        var thresholdRow = new Grid { Margin = new Thickness(0, 10, 0, 10) };
        thresholdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        thresholdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        thresholdRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ico = AppTheme.CreateIconTile("M2 8 H14 M2 4 H14 M2 12 H14 M6 2 V14", 34, 17);
        Grid.SetColumn(ico, 0);
        thresholdRow.Children.Add(ico);
        var textStack = new StackPanel { Margin = new Thickness(12, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var thresholdTitle = new TextBlock
        {
            Text = Loc.T("吸附阈值"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(thresholdTitle, Loc.T("设置项标题 吸附阈值"));
        textStack.Children.Add(thresholdTitle);
        textStack.Children.Add(new TextBlock
        {
            Text = Loc.T("物理像素 · 1–32 · 默认 8；选区边/角距离目标不超过该值时吸附。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        Grid.SetColumn(textStack, 1);
        thresholdRow.Children.Add(textStack);
        var stepper = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.InputBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Height = 32,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children =
                {
                    _thresholdMinusButton,
                    new Border { Width = 1, Height = 20, Background = AppTheme.BorderBrush, VerticalAlignment = VerticalAlignment.Center },
                    _thresholdBox,
                    new Border { Width = 1, Height = 20, Background = AppTheme.BorderBrush, VerticalAlignment = VerticalAlignment.Center },
                    _thresholdPlusButton,
                },
            },
            SnapsToDevicePixels = true,
        };
        Grid.SetColumn(stepper, 2);
        thresholdRow.Children.Add(stepper);
        stack.Children.Add(thresholdRow);
        AddSeparator(stack);
        AddSwitchRow(stack, "M5 2.5 L13 9 L8.8 9.8 L7.2 14.5 Z", Loc.T("截图时包含鼠标指针"), null,
            Loc.T("开启后在冻结帧中绘制当前鼠标指针（形状/热点/DPI 正确）；复制、保存、长截图首帧与贴图均包含指针，失败时自动回退为不含指针。"), _includeCursorBox);
        AddSeparator(stack);
        AddSwitchRow(stack, "M6 3.5 H12 M9 3.5 V7.8 M5.5 7.8 H12.5 L11 11 H7 Z M9 11 V15 M2.2 2.2 L14.2 14.2", Loc.T("截图时隐藏贴图"), null,
            Loc.T("开启后在冻结画面之前临时隐藏所有贴图窗口，覆盖层会话结束（复制/保存/取消/长截图完成）或全屏截图后自动恢复；贴图不会出现在截图中。"), _hidePinsBox);
        AddSeparator(stack);
        AddSwitchRow(stack, "M4 3 H12 V13 H4 Z M6 1.8 H10 V3 H6 Z M6 6 H10 M6 8.4 H10 M6 10.8 H8.6", Loc.T("启动时恢复上次的贴图"), Loc.T("默认开启"),
            Loc.T("退出时把仍存在的贴图（当前旋转/翻转后的图像 PNG + 位置/缩放/透明度）保存到 %LOCALAPPDATA%\\XhaiScreenCapture\\pins，下次启动自动恢复；索引损坏或缺图自动容错；已关闭的贴图不保存，关闭本开关退出时会清空持久化。"), _restorePinsOnStartupBox);
        AddSeparator(stack);
        AddSwitchRow(stack, "M3 4.5 H15 V13.5 H3 Z M5.5 4.5 V2.8 H13.5 V4.5 M7 8.4 L9 10.4 L12.5 6.6", Loc.T("记录截图历史"), Loc.T("默认开启"),
            Loc.T("每次成功输出（复制/保存/长截图/贴图另存为/全屏/快捷动作）均以 PNG 副本记入历史（%LOCALAPPDATA%\\XhaiScreenCapture\\history，最近 50 条自动淘汰最旧）；关闭后不再新增，已有历史仍可在托盘「截图历史…」中查看/清理。"), _historyEnabledBox);
        AddSeparator(stack);
        AddSwitchRow(stack, "M4 5.5 H13 V12.5 H4 Z M7 3.5 H9.5 V5.5 H7 Z M6.5 8.5 L8.4 10.4 L11.5 7.3", Loc.T("保存时同时复制到剪贴板"), null,
            Loc.T("Ctrl+S/保存（任意格式）成功后，把同一张合成图同时写入剪贴板（贴图另存为、快捷动作“截图并保存”同样生效）；自动保存产生的保存不会再次触发，避免递归。"), _copyOnSaveBox);
        AddSeparator(stack);
        AddSwitchRow(stack, "M4 5.5 H13 V12.5 H4 Z M7 3.5 H9.5 V5.5 H7 Z M9 11 V7.2 M7.5 8.7 L9 7.2 L10.5 8.7", Loc.T("复制时自动保存到保存目录"), null,
            Loc.T("Enter/完成/双击/全屏热键/固定区域/长截图复制成功后，按当前保存格式/质量、保存目录与文件名模板直接保存；与已有文件重名时自动追加 _2、_3… 不覆盖，保存失败只提示不影响复制。"), _autoSaveOnCopyBox);
        AddSeparator(stack);

        var mosaicStyleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button styleButton in _mosaicStyleButtons.Values)
        {
            styleButton.Margin = new Thickness(6, 0, 0, 0);
            mosaicStyleRow.Children.Add(styleButton);
        }

        AddSegmentedRow(stack, "M3.5 3.5 H8.3 V8.3 H3.5 Z M9.7 3.5 H14.5 V8.3 H9.7 Z M3.5 9.7 H8.3 V14.5 H3.5 Z M9.7 9.7 H14.5 V14.5 H9.7 Z",
            Loc.T("马赛克样式"), Loc.T("设置项标题 马赛克样式"),
            Loc.T("像素化（默认）或高斯模糊；仅影响之后新画的涂抹马赛克与区域马赛克标注，已有标注保持创建时样式。"), mosaicStyleRow);
        AddSeparator(stack);

        var mosaicSizeRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button sizeButton in _mosaicSizeButtons.Values)
        {
            sizeButton.Margin = new Thickness(6, 0, 0, 0);
            mosaicSizeRow.Children.Add(sizeButton);
        }

        AddSegmentedRow(stack, "M2 5 H14 M2 9 H14 M2 13 H14 M5 2 V16 M11 2 V16",
            Loc.T("马赛克强度 / 块大小"), Loc.T("设置项标题 马赛克强度"),
            Loc.T("小 = 6 / 中 = 10（默认）/ 大 = 16 物理像素；像素化按块取平均，高斯模糊使用对应半径与高斯核。仅影响之后新画的马赛克标注。"), mosaicSizeRow);
        AddSeparator(stack);

        // v0.16 文字标注字号 / 底色
        var textSizeRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button sizeButton in _textSizeButtons.Values)
        {
            sizeButton.Margin = new Thickness(6, 0, 0, 0);
            textSizeRow.Children.Add(sizeButton);
        }

        AddSegmentedRow(stack, "M4 6 H12 M4 10 H10 M4 14 H8",
            Loc.T("文字标注字号"), Loc.T("设置项标题 文字标注字号"),
            Loc.T("小 18 / 中 24（默认）/ 大 32 DIP；新建文字使用当前设置，已有标注保持创建时字号（移动/编辑/撤销保持）。"), textSizeRow);
        AddSeparator(stack);

        var textBackgroundRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button backgroundButton in _textBackgroundButtons.Values)
        {
            backgroundButton.Margin = new Thickness(6, 0, 0, 0);
            textBackgroundRow.Children.Add(backgroundButton);
        }

        AddSegmentedRow(stack, "M3 4 H13 V12 H3 Z M3 4 L13 12",
            Loc.T("文字标注底色"), Loc.T("设置项标题 文字标注底色"),
            Loc.T("无（默认，文字色 + 阴影）/ 白底（半透明浅色圆角底 + 深色文字）/ 黑底（半透明深色圆角底 + 白色文字）；带内边距与圆角，导出一致。"), textBackgroundRow);
        AddSeparator(stack);

        // v0.16 文字水印区块
        AddSwitchRow(stack, "M2.5 4.5 H13.5 V11.5 H2.5 Z M5 4.5 V11.5 M8 4.5 V11.5 M11 4.5 V11.5",
            Loc.T("启用文字水印"), Loc.T("默认关闭"),
            Loc.T("开启且水印文字非空时，所有输出图像（截图复制/保存、长截图、贴图、全屏、固定区域、历史、自动保存）在导出阶段叠加水印；覆盖层预览不显示，水印不进撤销栈、不可编辑。"), _watermarkEnabledBox);
        AddSeparator(stack);
        AddWatermarkTextRow(stack);
        AddSeparator(stack);

        var watermarkPositionRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button positionButton in _watermarkPositionButtons.Values)
        {
            positionButton.Margin = new Thickness(6, 0, 0, 0);
            watermarkPositionRow.Children.Add(positionButton);
        }

        AddSegmentedRow(stack, "M2.5 2.5 H13.5 V13.5 H2.5 Z M8 5 V11 M5 8 H11",
            Loc.T("水印位置"), Loc.T("设置项标题 水印位置"),
            Loc.T("右下（默认）/ 左下 / 右上 / 左上 / 平铺（-30° 斜向重复网格）；边距约 16–24 px，字号按输出短边自适应 14–72 px。"), watermarkPositionRow);
        AddSeparator(stack);

        var watermarkOpacityRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button opacityButton in _watermarkOpacityButtons.Values)
        {
            opacityButton.Margin = new Thickness(6, 0, 0, 0);
            watermarkOpacityRow.Children.Add(opacityButton);
        }

        AddSegmentedRow(stack, "M8 6.5 A1.5 1.5 0 1 1 7.99 6.5 Z M2 8 H6.2 M9.8 8 H14",
            Loc.T("水印透明度"), Loc.T("设置项标题 水印透明度"),
            Loc.T("浅 25% / 中 45%（默认）/ 深 65%；水印使用深色墨 #111827 乘以档位透明度。"), watermarkOpacityRow);
        AddSeparator(stack);

        // v0.17 OCR 识别语言
        var ocrLanguageRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button languageButton in _ocrLanguageButtons.Values)
        {
            languageButton.Margin = new Thickness(6, 0, 0, 0);
            ocrLanguageRow.Children.Add(languageButton);
        }

        AddSegmentedRow(stack, "M3 4 H13 V12 H3 Z M5.5 7.2 L7.5 9.2 L10.8 5.8 M3 7.5 H1.8 M3 10 H2",
            Loc.T("OCR 识别语言"), Loc.T("设置项标题 OCR 识别语言"),
            Loc.T("自动（中文优先，默认）：优先 zh-Hans-CN、其次 en-US；简体中文 zh-Hans-CN / 英文 en-US；所选语言包未安装时提示并回退自动。"), ocrLanguageRow);

        var page = new StackPanel();
        page.Children.Add(AppTheme.CreateCard(stack, padding: 16, marginBottom: 11));
        page.Children.Add(BuildCustomCommandCard());
        page.Children.Add(BuildImageHostCard());
        return page;
    }

    private UIElement BuildCustomCommandCard()
    {
        var stack = new StackPanel();
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = CreateCardTitle(Loc.T("自定义动作"));
        AutomationProperties.SetName(title, Loc.T("设置项标题 自定义动作"));
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        var badge = new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 2, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = Loc.T("异步 · 30 秒超时"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.ChipForegroundBrush,
            },
        };
        Grid.SetColumn(badge, 1);
        header.Children.Add(badge);
        stack.Children.Add(header);

        AddSwitchRow(stack,
            "M3 4 H13 V12 H3 Z M5.5 7 L7.5 9 L10.8 5.6",
            Loc.T("启用自定义命令"),
            Loc.T("默认关闭"),
            Loc.T("开启后按触发时机异步执行下方命令模板；命令文本不写入日志（只记录长度）。"),
            _customCommandEnabledBox);
        AddSeparator(stack);

        var commandStack = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
        var commandTitle = new TextBlock
        {
            Text = Loc.T("命令"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(commandTitle, Loc.T("设置项标题 自定义命令"));
        commandStack.Children.Add(commandTitle);
        commandStack.Children.Add(new TextBlock
        {
            Text = Loc.T("命令行模板（单行，最长 2000 字符），例如 powershell -NoProfile -File D:\\scripts\\upload.ps1 \"{file}\"。占位符：{file}（图像文件路径；保存后为实际保存文件，复制后为临时 PNG）、{type}（截图/长截图/贴图）、{w}/{h}（物理像素）；路径含空格时请加引号。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        _customCommandBox.Margin = new Thickness(0, 7, 0, 0);
        commandStack.Children.Add(_customCommandBox);
        stack.Children.Add(commandStack);
        AddSeparator(stack);

        var triggerRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button triggerButton in _customCommandTriggerButtons.Values)
        {
            triggerButton.Margin = new Thickness(6, 0, 0, 0);
            triggerRow.Children.Add(triggerButton);
        }

        AddSegmentedRow(stack, "M3 4 H13 V12 H3 Z M5.5 7.2 L7.5 9.2 L10.8 5.8",
            Loc.T("触发时机"), Loc.T("设置项标题 自定义动作触发时机"),
            Loc.T("保存后（默认）/ 复制后 / 保存与复制后。保存后=真实保存（Ctrl+S/长截图/贴图另存/快捷保存）；复制后=真实复制到剪贴板（编辑完成/全屏/固定区域），先把 PNG 写到 %TEMP%\\XhaiScreenCapture\\actions\\ 作为 {file}；保存与复制后=任一事件（同一次保存同时复制只执行一次）。自动保存/保存时复制等次级动作不触发，动作写剪贴板也不再次触发。"),
            triggerRow);
        AddSeparator(stack);

        stack.Children.Add(CreateHint(
            Loc.T("异步执行不阻塞界面；约 30 秒超时并结束进程树。退出码 0 → 气泡「自定义动作已执行」；stdout 非空时 trim 后自动写入剪贴板，并在气泡显示前 80 个字符摘要；非 0/超时/启动失败 → 气泡错误并写日志（不含命令原文）。"),
            marginTop: 8,
            marginBottom: 0));
        var card = AppTheme.CreateCard(stack, padding: 16, marginBottom: 11);
        AutomationProperties.SetName(card, Loc.T("自定义动作卡片"));
        return card;
    }

    private UIElement BuildImageHostCard()
    {
        var stack = new StackPanel();
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = CreateCardTitle(Loc.T("图床上传"));
        AutomationProperties.SetName(title, Loc.T("设置项标题 图床上传"));
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        var badge = new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 2, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = "HTTP POST · multipart/form-data",
                FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI"),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.ChipForegroundBrush,
            },
        };
        Grid.SetColumn(badge, 1);
        header.Children.Add(badge);
        stack.Children.Add(header);

        AddSwitchRow(stack,
            "M8 2.5 V10.5 M4.8 7.4 L8 10.6 L11.2 7.4 M3 13.5 H13",
            Loc.T("启用图床上传"),
            Loc.T("默认关闭"),
            Loc.T("开启后可按自动时机上传输出 PNG，且在截图历史面板启用「上传到图床」按钮；上传地址与请求头不会写入日志。"),
            _imageHostEnabledBox);
        AddSeparator(stack);

        var urlStack = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
        var urlTitle = new TextBlock
        {
            Text = Loc.T("上传地址"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(urlTitle, Loc.T("设置项标题 图床上传地址"));
        urlStack.Children.Add(urlTitle);
        urlStack.Children.Add(new TextBlock
        {
            Text = Loc.T("仅支持 http/https 绝对 URL（最长 2048 字符）；POST 到该地址。不会写入日志。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        _imageHostUrlBox.Margin = new Thickness(0, 7, 0, 0);
        urlStack.Children.Add(_imageHostUrlBox);
        stack.Children.Add(urlStack);
        AddSeparator(stack);

        var headersStack = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
        var headersTitle = new TextBlock
        {
            Text = Loc.T("请求头"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(headersTitle, Loc.T("设置项标题 图床请求头"));
        headersStack.Children.Add(headersTitle);
        headersStack.Children.Add(new TextBlock
        {
            Text = Loc.T("每行一条 Name: Value，可空；例如 Authorization: Bearer xxx（最长 8192 字符）。不会写入日志；Content-Type / Content-Length 由上传器管理。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        _imageHostHeadersBox.Margin = new Thickness(0, 7, 0, 0);
        headersStack.Children.Add(_imageHostHeadersBox);
        stack.Children.Add(headersStack);
        AddSeparator(stack);

        var fieldsGrid = new Grid { Margin = new Thickness(0, 10, 0, 10) };
        fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        fieldsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var fieldStack = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        var fieldTitle = new TextBlock
        {
            Text = Loc.T("文件字段名"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(fieldTitle, Loc.T("设置项标题 图床文件字段名"));
        fieldStack.Children.Add(fieldTitle);
        fieldStack.Children.Add(new TextBlock
        {
            Text = Loc.T("multipart/form-data 文件字段名，默认 file（最长 128 字符）。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        _imageHostFieldBox.Margin = new Thickness(0, 7, 0, 0);
        fieldStack.Children.Add(_imageHostFieldBox);
        Grid.SetColumn(fieldStack, 0);
        fieldsGrid.Children.Add(fieldStack);

        var linkStack = new StackPanel();
        var linkTitle = new TextBlock
        {
            Text = Loc.T("响应链接字段"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(linkTitle, Loc.T("设置项标题 图床响应链接字段"));
        linkStack.Children.Add(linkTitle);
        linkStack.Children.Add(new TextBlock
        {
            Text = Loc.T("dot 路径，如 data.url（支持 a.b[0].c 与 $.data.url）；留空则取整个响应文本。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        _imageHostLinkPathBox.Margin = new Thickness(0, 7, 0, 0);
        linkStack.Children.Add(_imageHostLinkPathBox);
        Grid.SetColumn(linkStack, 2);
        fieldsGrid.Children.Add(linkStack);
        stack.Children.Add(fieldsGrid);
        AddSeparator(stack);

        var triggerRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (Button triggerButton in _imageHostTriggerButtons.Values)
        {
            triggerButton.Margin = new Thickness(6, 0, 0, 0);
            triggerRow.Children.Add(triggerButton);
        }

        AddSegmentedRow(stack, "M3 4 H13 V12 H3 Z M5.5 7.2 L7.5 9.2 L10.8 5.8",
            Loc.T("自动上传时机"), Loc.T("设置项标题 图床上传时机"),
            Loc.T("不自动（默认）/ 保存后 / 复制后 / 保存与复制后；语义与自定义动作相同（真实保存/复制事件、防递归；保存与复制后同一事件只上传一次）。历史面板「上传到图床」为手动入口，需启用且地址有效。"),
            triggerRow);
        AddSeparator(stack);

        stack.Children.Add(CreateHint(
            Loc.T("POST multipart/form-data：文件字段名=上方设置，文件名按文件名模板/时间命名 .png，Content-Type image/png（无论当前保存格式）。2xx 成功后按响应链接字段从 JSON 提取链接；响应非 JSON、字段缺失或为空时回退整个响应文本（trim 后非空）→ 写入剪贴板并气泡「已上传，链接已复制」；HTTP 非 2xx/网络错误/空响应/超时（约 30 秒）→ 气泡错误并写日志。异步不阻塞 UI；URL、请求头与响应链接不写入日志。"),
            marginTop: 8,
            marginBottom: 0));
        var card = AppTheme.CreateCard(stack, padding: 16, marginBottom: 0);
        AutomationProperties.SetName(card, Loc.T("图床上传卡片"));
        return card;
    }

    private void AddWatermarkTextRow(StackPanel parent)
    {
        var row = new Grid { Margin = new Thickness(0, 10, 0, 10) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = AppTheme.CreateIconTile("M2 4 H14 M2 8 H14 M2 12 H10 M4 2 V14", 34, 17);
        Grid.SetColumn(icon, 0);
        row.Children.Add(icon);

        var textStack = new StackPanel { Margin = new Thickness(12, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var titleBlock = new TextBlock
        {
            Text = Loc.T("水印文字"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(titleBlock, Loc.T("设置项标题 水印文字"));
        textStack.Children.Add(titleBlock);
        textStack.Children.Add(new TextBlock
        {
            Text = Loc.F($"默认「{Loc.P(WatermarkLayout.DefaultText, "Xhai Screen Capture")}」，最多 {AppSettings.MaxWatermarkTextLength} 个字符；留空时不叠加水印。"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        Grid.SetColumn(textStack, 1);
        row.Children.Add(textStack);

        _watermarkTextBox.Width = 204;
        _watermarkTextBox.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_watermarkTextBox, 2);
        row.Children.Add(_watermarkTextBox);
        parent.Children.Add(row);
    }

    private void AddSwitchRow(StackPanel parent, string iconPath, string title, string? badge, string desc, CheckBox box)
    {
        var row = new Grid { Margin = new Thickness(0, 10, 0, 10) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = AppTheme.CreateIconTile(iconPath, 34, 17);
        Grid.SetColumn(icon, 0);
        row.Children.Add(icon);

        var textStack = new StackPanel { Margin = new Thickness(12, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        var titleBlock = new TextBlock
        {
            Text = title,
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(titleBlock, Loc.F($"设置项标题 {title}"));
        titleRow.Children.Add(titleBlock);
        if (!string.IsNullOrEmpty(badge))
        {
            titleRow.Children.Add(new Border
            {
                Background = AppTheme.AccentSoftBrush,
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(7, 1, 7, 2),
                Margin = new Thickness(7, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = badge,
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.AccentTextBrush,
                },
            });
        }

        textStack.Children.Add(titleRow);
        textStack.Children.Add(new TextBlock
        {
            Text = desc,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        Grid.SetColumn(textStack, 1);
        row.Children.Add(textStack);

        box.Margin = new Thickness(0, 6, -12, 0);
        box.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(box, 2);
        row.Children.Add(box);
        parent.Children.Add(row);
    }

    private static void AddSegmentedRow(StackPanel parent, string iconPath, string title, string titleAutomationName, string desc, StackPanel buttons)
    {
        if (Loc.IsEnglish)
        {
            // 英文标签更长：标题与说明占满整行，分段按钮另起一行，避免挤窄说明文字。
            var englishRow = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var englishIcon = AppTheme.CreateIconTile(iconPath, 34, 17);
            Grid.SetColumn(englishIcon, 0);
            header.Children.Add(englishIcon);
            var englishText = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            var englishTitle = new TextBlock
            {
                Text = title,
                FontFamily = AppTheme.FontFamily,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.TextBrush,
            };
            AutomationProperties.SetName(englishTitle, titleAutomationName);
            englishText.Children.Add(englishTitle);
            englishText.Children.Add(new TextBlock
            {
                Text = desc,
                FontFamily = AppTheme.FontFamily,
                FontSize = 12,
                Foreground = AppTheme.MutedBrush,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18,
                Margin = new Thickness(0, 2, 0, 0),
            });
            Grid.SetColumn(englishText, 1);
            header.Children.Add(englishText);
            englishRow.Children.Add(header);
            var buttonWrap = new WrapPanel { Margin = new Thickness(46, 8, 0, 0), Orientation = Orientation.Horizontal };
            buttons.VerticalAlignment = VerticalAlignment.Center;
            while (buttons.Children.Count > 0)
            {
                UIElement child = buttons.Children[0];
                buttons.Children.RemoveAt(0);
                buttonWrap.Children.Add(child);
            }

            englishRow.Children.Add(buttonWrap);
            parent.Children.Add(englishRow);
            return;
        }

        var row = new Grid { Margin = new Thickness(0, 10, 0, 10) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = AppTheme.CreateIconTile(iconPath, 34, 17);
        Grid.SetColumn(icon, 0);
        row.Children.Add(icon);

        var textStack = new StackPanel { Margin = new Thickness(12, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var titleBlock = new TextBlock
        {
            Text = title,
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
        };
        AutomationProperties.SetName(titleBlock, titleAutomationName);
        textStack.Children.Add(titleBlock);
        textStack.Children.Add(new TextBlock
        {
            Text = desc,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            Margin = new Thickness(0, 2, 0, 0),
        });
        Grid.SetColumn(textStack, 1);
        row.Children.Add(textStack);

        buttons.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(buttons, 2);
        row.Children.Add(buttons);
        parent.Children.Add(row);
    }

    private static void AddSeparator(StackPanel parent)
    {
        parent.Children.Add(new Border { Height = 1, Background = AppTheme.BorderBrush, SnapsToDevicePixels = true });
    }

    private UIElement BuildAppearancePage()
    {
        // v0.20 外观主题卡片（浅色 / 深色 / 跟随系统）
        var themeTitle = CreateCardTitle(Loc.T("外观主题"));
        AutomationProperties.SetName(themeTitle, Loc.T("设置项标题 外观主题"));
        var themeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        AutomationProperties.SetName(themeRow, Loc.T("外观主题选项"));
        foreach (AppThemeMode mode in AppThemeModes.All)
        {
            Button themeButton = _themeButtons[mode];
            themeButton.Margin = new Thickness(0, 0, 8, 0);
            themeRow.Children.Add(themeButton);
        }

        var themeStack = new StackPanel();
        themeStack.Children.Add(themeTitle);
        themeStack.Children.Add(themeRow);
        themeStack.Children.Add(CreateHint(
            Loc.T("浅色为默认风格 A；深色使用深色配色并保留品牌蓝青渐变强调色；跟随系统读取 Windows 应用深浅色设置（AppsUseLightTheme），系统切换时自动更新。保存后立即生效、无需重启；截图与 OCR/预览内容不受主题影响。"),
            marginTop: 8));
        var themeCard = AppTheme.CreateCard(themeStack, padding: 16, marginBottom: 11);
        AutomationProperties.SetName(themeCard, Loc.T("外观主题卡片"));

        // v0.21 界面语言卡片（简体中文 / English）
        var languageTitle = CreateCardTitle(Loc.P("界面语言", "Language"));
        AutomationProperties.SetName(languageTitle, Loc.P("设置项标题 界面语言", "Language section title"));
        var languageRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        AutomationProperties.SetName(languageRow, Loc.P("界面语言选项", "Language options"));
        foreach (UiLanguage language in UiLanguages.All)
        {
            Button languageButton = _uiLanguageButtons[language];
            languageButton.Margin = new Thickness(0, 0, 8, 0);
            languageRow.Children.Add(languageButton);
        }

        var languageStack = new StackPanel();
        languageStack.Children.Add(languageTitle);
        languageStack.Children.Add(languageRow);
        languageStack.Children.Add(CreateHint(
            Loc.P(
                Loc.T("简体中文为默认界面；选择 English 并保存后全部界面（设置、OCR/二维码/历史面板、对话框、覆盖层工具栏与提示、托盘菜单、保存对话框、关于页功能一览）立即切换为英文，无需重启；中文模式文案与 UIA 名称保持 v0.20 不变。"),
                "Simplified Chinese is the default. Choose English and save to switch all UI (settings, OCR/QR/history panels, dialogs, overlay toolbar and hints, tray menu, save dialogs, About feature list) to English immediately without restarting; Chinese UI and UIA names remain unchanged."),
            marginTop: 8));
        var languageCard = AppTheme.CreateCard(languageStack, padding: 16, marginBottom: 11);
        AutomationProperties.SetName(languageCard, Loc.P("界面语言卡片", "Language card"));

        // 界面字体卡片
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = CreateCardTitle(Loc.T("界面字体"));
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        Grid.SetColumn(_fontStatusPill, 1);
        header.Children.Add(_fontStatusPill);

        var fontRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        var fontHost = new Border
        {
            Background = AppTheme.SurfaceBrush,
            BorderBrush = AppTheme.InputBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Width = 250,
            Height = 36,
            Margin = new Thickness(0, 0, 8, 0),
            Child = BuildFontInputContent(),
            SnapsToDevicePixels = true,
        };
        fontRow.Children.Add(fontHost);
        Button resetFontButton = AppTheme.CreateButton(Loc.F($"恢复默认（{AppBrand.DefaultUiFont}）"), AppButtonKind.Ghost, Loc.IsEnglish ? 172 : 138, 36);
        resetFontButton.Padding = new Thickness(8, 0, 8, 0);
        AutomationProperties.SetName(resetFontButton, Loc.F($"恢复默认（{AppBrand.DefaultUiFont}）"));
        AppTheme.SetToolTip(resetFontButton, Loc.F($"恢复默认界面字体：{AppBrand.DefaultUiFont}"));
        resetFontButton.Click += (_, _) => ResetFontToDefault();
        fontRow.Children.Add(resetFontButton);

        var fontStack = new StackPanel();
        fontStack.Children.Add(header);
        fontStack.Children.Add(fontRow);
        fontStack.Children.Add(_fontPreviewBorder);
        var fontCard = AppTheme.CreateCard(fontStack, padding: 16, marginBottom: 11);

        // 工具栏文字标签开关卡片
        var toggleStack = new StackPanel { Margin = new Thickness(0, -2, 0, -2) };
        AddSwitchRow(toggleStack, "M2 3 H14 V13 H2 Z M2 6.5 H14 M6.5 6.5 V13", Loc.T("工具栏显示文字标签"), null,
            Loc.T("默认开启：截图工具栏显示「图标 + 中文名」；关闭后仅显示图标（悬停提示名称与快捷键），窄选区下自动换行。"), _toolbarLabelsBox);
        var toggleCard = AppTheme.CreateCard(toggleStack, padding: 16, marginBottom: 0);

        var page = new StackPanel();
        page.Children.Add(themeCard);
        page.Children.Add(languageCard);
        page.Children.Add(fontCard);
        page.Children.Add(toggleCard);
        return page;
    }

    private UIElement BuildFontInputContent()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var aa = new TextBlock
        {
            Text = "Aa",
            FontFamily = AppTheme.FontFamily,
            FontSize = 13,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(11, 0, 6, 0),
        };
        Grid.SetColumn(aa, 0);
        grid.Children.Add(aa);
        Grid.SetColumn(_fontBox, 1);
        grid.Children.Add(_fontBox);
        Grid.SetColumn(_fontDropButton, 2);
        grid.Children.Add(_fontDropButton);
        return grid;
    }

    private UIElement BuildAboutPage()
    {
        string version = GetVersion();
        var stack = new StackPanel();
        var hero = new StackPanel { Orientation = Orientation.Horizontal };
        Image? iconImage = AppIcon.CreateImage(64);
        if (iconImage is not null)
        {
            iconImage.VerticalAlignment = VerticalAlignment.Center;
            iconImage.Margin = new Thickness(0, 0, 14, 0);
            iconImage.Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 8, Direction = 270, Opacity = 0.25, Color = Color.FromRgb(0x0B, 0x63, 0xC5) };
            hero.Children.Add(iconImage);
        }

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var nameRow = new StackPanel { Orientation = Orientation.Horizontal };
        nameRow.Children.Add(new TextBlock
        {
            Text = AppBrand.Name,
            FontFamily = AppTheme.FontFamily,
            FontSize = 18,
            FontWeight = FontWeights.ExtraBold,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        });
        var versionText = new TextBlock
        {
            Text = $"v{version}",
            FontFamily = AppTheme.FontFamily,
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.ChipForegroundBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(versionText, Loc.F($"版本 {version}"));
        nameRow.Children.Add(new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(7, 2, 7, 3),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = versionText,
        });
        text.Children.Add(nameRow);

        var metaRow = new WrapPanel { Margin = new Thickness(0, 3, 0, 0) };
        metaRow.Children.Add(new TextBlock
        {
            Text = Loc.T("Windows 桌面截图工具 · C# WPF · .NET 10 · 仅 Windows"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 0, 10, 0),
        });
        metaRow.Children.Add(new TextBlock
        {
            Text = Loc.F($"作者：{AppBrand.Author}"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = AppTheme.TextSecondaryBrush,
        });
        text.Children.Add(metaRow);

        var tags = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) };
        foreach (string tag in new[] { Loc.T("截图标注"), Loc.T("多边形截图"), Loc.T("长截图"), Loc.T("贴图置顶"), Loc.T("OCR 提取"), Loc.T("取色放大镜"), Loc.T("窗口吸附") })
        {
            tags.Children.Add(new Border
            {
                Background = AppTheme.ChipBackgroundBrush,
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(9, 3, 9, 4),
                Margin = new Thickness(0, 0, 6, 4),
                Child = new TextBlock
                {
                    Text = tag,
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.ChipForegroundBrush,
                },
            });
        }

        text.Children.Add(tags);
        hero.Children.Add(text);
        stack.Children.Add(hero);

        var foot = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        foot.Children.Add(new Border { Height = 1, Background = AppTheme.BorderBrush, Margin = new Thickness(0, 0, 0, 11) });
        foot.Children.Add(CreateHint(Loc.T("默认热键 Alt+A；截图时按 C 复制光标像素色值（#RRGGBB）；长截图 L、贴图 P、提取文字 O、自动打码 M、识别二维码 Q、多边形截图 G；固定区域热键 Ctrl+Alt+F。"), marginTop: 0, marginBottom: 4, small: true));
        foot.Children.Add(CreateHint(Loc.T("项目代号 xhai-screen-capture。"), marginTop: 0, marginBottom: 0, small: true));
        stack.Children.Add(foot);

        var card = AppTheme.CreateCard(stack, padding: 18, marginBottom: 11);
        AutomationProperties.SetName(card, Loc.T("关于信息"));

        // 页面在 ScrollViewer 内滚动；900×600 窗口与底部取消/保存固定，功能一览用 2×2 分组卡片完整展示。
        var page = new StackPanel();
        page.Children.Add(card);
        page.Children.Add(BuildUpdateCard());
        page.Children.Add(BuildFeatureOverviewCard());
        return page;
    }

    /// <summary>v0.23 关于页「更新」卡：当前版本、自动检查开关、更新源（默认/自定义/恢复默认）、立即检查、上次检查时间与状态。</summary>
    private UIElement BuildUpdateCard()
    {
        string version = GetVersion();
        var stack = new StackPanel();

        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = CreateCardTitle(Loc.P("更新", "Updates"));
        AutomationProperties.SetName(title, Loc.P("设置项标题 更新", "Updates section title"));
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        var versionBadge = new Border
        {
            Background = AppTheme.ChipBackgroundBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 2, 9, 3),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = Loc.F($"当前版本 v{version}"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = AppTheme.ChipForegroundBrush,
            },
        };
        AutomationProperties.SetName(versionBadge, Loc.F($"当前版本 v{version}"));
        Grid.SetColumn(versionBadge, 1);
        header.Children.Add(versionBadge);
        stack.Children.Add(header);

        AddSwitchRow(stack, "M8 2 V10 M4.8 7 L8 10.2 L11.2 7 M3 12.8 H13", Loc.P("自动检查更新", "Automatically check for updates"), null,
            Loc.P(
                "启动后约 30 秒自动检查一次，之后每 24 小时检查一次；正在截图、录制或打开对话框时跳过并稍后再试，失败静默记日志；关闭后仍可手动检查。",
                "Checks about 30 seconds after startup, then every 24 hours; skipped while capturing, recording or a dialog is open (retried later); failures are logged silently; manual checks remain available when off."),
            _autoUpdateCheckBox);

        var feedLabel = new TextBlock
        {
            Text = Loc.P("更新源地址", "Update feed URL"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            Margin = new Thickness(0, 6, 0, 5),
        };
        stack.Children.Add(feedLabel);
        var feedRow = new Grid();
        feedRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        feedRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_updateFeedUrlBox, 0);
        feedRow.Children.Add(_updateFeedUrlBox);
        _updateRestoreDefaultButton.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(_updateRestoreDefaultButton, 1);
        feedRow.Children.Add(_updateRestoreDefaultButton);
        stack.Children.Add(feedRow);
        stack.Children.Add(CreateHint(
            Loc.F($"默认更新源：{UpdateFeedRules.DefaultFeedUrl}；留空或与默认地址一致时使用内置默认源，也可填写自定义 http/https 绝对地址。"),
            marginTop: 6, marginBottom: 2));

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        actions.Children.Add(_updateCheckButton);
        _updateClearSkippedButton.Margin = new Thickness(8, 0, 0, 0);
        actions.Children.Add(_updateClearSkippedButton);
        stack.Children.Add(actions);
        stack.Children.Add(_updateStatusText);

        var updateCard = AppTheme.CreateCard(stack, padding: 16, marginBottom: 11);
        AutomationProperties.SetName(updateCard, Loc.T("更新卡片"));
        return updateCard;
    }

    private async Task CheckUpdateNowFromSettingsAsync()
    {
        if (_updateChecking || _checkUpdateNow is null)
        {
            return;
        }

        ShowError(string.Empty);
        string raw = _updateFeedUrlBox.Text.Trim();
        if (!UpdateFeedRules.TryNormalizeFeedUrl(raw, out string normalized, out string? error))
        {
            SelectPage(SettingsPage.About, focusPrimary: false);
            ShowError(Loc.F($"更新源地址无效：{error} 未保存任何更改。"));
            _updateFeedUrlBox.Focus();
            return;
        }

        string effectiveUrl = UpdateFeedRules.ResolveFeedUrl(normalized);
        _updateChecking = true;
        _updateCheckButton.IsEnabled = false;
        _updateStatusMessage = Loc.T("正在检查更新…");
        RefreshUpdateStatusText();
        try
        {
            await _checkUpdateNow(effectiveUrl);
        }
        catch (Exception ex)
        {
            _updateStatusMessage = Loc.F($"检查更新失败：{ex.Message}");
            RefreshUpdateStatusText();
        }
        finally
        {
            _updateChecking = false;
            _updateCheckButton.IsEnabled = _checkUpdateNow is not null;
        }
    }

    /// <summary>v0.23：由 App 在检查/跳过/清除/下载完成后刷新更新卡的上次检查时间、跳过版本与状态；不修改未保存的其它输入。</summary>
    public void RefreshUpdateState(string lastUpdateCheck, string skippedVersion, string? statusMessage)
    {
        if (SettingsCodec.TryNormalizeLastUpdateCheck(lastUpdateCheck, out string normalizedLast))
        {
            _updateLastCheck = normalizedLast;
        }

        if (SettingsCodec.TryNormalizeUpdateSkippedVersion(skippedVersion, out string normalizedSkipped))
        {
            _updateSkippedVersion = normalizedSkipped;
        }

        if (statusMessage is not null)
        {
            _updateStatusMessage = statusMessage;
        }

        RefreshUpdateStatusText();
    }

    private void RefreshUpdateStatusText()
    {
        if (_updateStatusText is null)
        {
            return;
        }

        string lastDisplay = FormatLastCheckLocal(_updateLastCheck);
        string skipSuffix = string.IsNullOrEmpty(_updateSkippedVersion) ? string.Empty : Loc.F($" · 已跳过版本 {_updateSkippedVersion}");
        string text;
        if (string.IsNullOrEmpty(_updateLastCheck))
        {
            string baseText = string.IsNullOrEmpty(_updateStatusMessage) ? Loc.T("尚未检查更新") : _updateStatusMessage!;
            text = baseText + skipSuffix;
        }
        else
        {
            string status = string.IsNullOrEmpty(_updateStatusMessage)
                ? (_autoUpdateCheckBox?.IsChecked == true ? Loc.T("自动检查已开启") : Loc.T("自动检查已关闭"))
                : _updateStatusMessage!;
            text = Loc.F($"上次检查：{lastDisplay} · {status}") + skipSuffix;
        }

        _updateStatusText.Text = text;
        AutomationProperties.SetName(_updateStatusText, text);
        if (_updateClearSkippedButton is not null)
        {
            _updateClearSkippedButton.Visibility = string.IsNullOrEmpty(_updateSkippedVersion) ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private static string FormatLastCheckLocal(string utc)
    {
        if (string.IsNullOrWhiteSpace(utc)
            || !DateTimeOffset.TryParse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
        {
            return Loc.T("尚未检查");
        }

        return parsed.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private UIElement BuildFeatureOverviewCard()
    {
        var stack = new StackPanel();
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        header.Children.Add(new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(10),
            Background = AppTheme.TileBackgroundBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Child = AppTheme.CreateIcon("M8 1.6 L9.6 6.2 L14.4 7.8 L9.6 9.4 L8 14 L6.4 9.4 L1.6 7.8 L6.4 6.2 Z", 17, AppTheme.AccentBrush, 1.6),
            SnapsToDevicePixels = true,
        });
        var headerText = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        headerText.Children.Add(CreateCardTitle(Loc.T("功能一览")));
        headerText.Children.Add(new TextBlock
        {
            Text = Loc.F($"v{GetVersion()} 全部能力，按使用流程分组"),
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            Foreground = AppTheme.MutedBrush,
            Margin = new Thickness(0, 2, 0, 0),
        });
        header.Children.Add(headerText);
        stack.Children.Add(header);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        int rowCount = (FeatureCatalog.Groups.Count + 1) / 2;
        for (int i = 0; i < rowCount; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        for (int i = 0; i < FeatureCatalog.Groups.Count; i++)
        {
            FeatureGroup group = FeatureCatalog.Groups[i];
            Border groupCard = CreateFeatureGroupCard(group);
            bool leftColumn = i % 2 == 0;
            bool lastRow = i / 2 == rowCount - 1;
            groupCard.Margin = new Thickness(leftColumn ? 0 : 5, 0, leftColumn ? 5 : 0, lastRow ? 0 : 10);
            Grid.SetRow(groupCard, i / 2);
            Grid.SetColumn(groupCard, i % 2);
            grid.Children.Add(groupCard);
        }

        stack.Children.Add(grid);
        var card = AppTheme.CreateCard(stack, padding: 16, marginBottom: 0);
        AutomationProperties.SetName(card, Loc.T("功能一览卡片"));
        return card;
    }

    private static Border CreateFeatureGroupCard(FeatureGroup group)
    {
        var content = new StackPanel();
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(8),
            Background = AppTheme.TileBackgroundBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Child = AppTheme.CreateIcon(GetFeatureGroupIconPath(group.Key), 14, AppTheme.AccentBrush, 1.7),
            SnapsToDevicePixels = true,
        });
        titleRow.Children.Add(new TextBlock
        {
            Text = group.Title,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.TextBrush,
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        });
        content.Children.Add(titleRow);

        foreach (string item in group.Items)
        {
            var itemGrid = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var dot = new Border
            {
                Width = 4,
                Height = 4,
                CornerRadius = new CornerRadius(2),
                Background = AppTheme.AccentBrush,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(2, 6, 7, 0),
                SnapsToDevicePixels = true,
            };
            Grid.SetColumn(dot, 0);
            itemGrid.Children.Add(dot);
            var itemText = new TextBlock
            {
                Text = item,
                FontFamily = AppTheme.FontFamily,
                FontSize = 11.5,
                Foreground = AppTheme.TextSecondaryBrush,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17.5,
            };
            Grid.SetColumn(itemText, 1);
            itemGrid.Children.Add(itemText);
            content.Children.Add(itemGrid);
        }

        return new Border
        {
            Background = AppTheme.SurfaceMutedBrush,
            BorderBrush = AppTheme.BorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(11),
            Padding = new Thickness(11, 10, 11, 11),
            Child = content,
            SnapsToDevicePixels = true,
            UseLayoutRounding = true,
        };
    }

    private static string GetFeatureGroupIconPath(string key) => key switch
    {
        FeatureCatalog.CaptureKey => "M2.5 5.5 V3 A0.5 0.5 0 0 1 3 2.5 H5.5 M10.5 2.5 H13 A0.5 0.5 0 0 1 13.5 3 V5.5 M13.5 10.5 V13 A0.5 0.5 0 0 1 13 13.5 H10.5 M5.5 13.5 H3 A0.5 0.5 0 0 1 2.5 13 V10.5",
        FeatureCatalog.AnnotateKey => "M2.5 13.5 L3.3 10 L10.6 2.7 A1.3 1.3 0 0 1 12.5 4.6 L5.2 11.9 Z M9.3 4 L11.2 5.9",
        FeatureCatalog.OutputKey => "M8 10.5 V2.6 M5.1 5.5 L8 2.6 L10.9 5.5 M3 9.4 V12.6 A0.8 0.8 0 0 0 3.8 13.4 H12.2 A0.8 0.8 0 0 0 13 12.6 V9.4",
        _ => "M1.8 5 H8.5 M11.6 5 H14.2 M1.8 11 H4.3 M7.4 11 H14.2 M10 1.8 A1.8 1.8 0 1 1 9.99 1.8 Z M5.8 7.8 A1.8 1.8 0 1 1 5.79 7.8 Z",
    };

    // ------------------------------------------------------------------ 通用控件辅助

    private static TextBlock CreateCardTitle(string text) => new()
    {
        Text = text,
        FontFamily = AppTheme.FontFamily,
        FontSize = 13,
        FontWeight = FontWeights.Bold,
        Foreground = AppTheme.TextBrush,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private static Border CreateStatusPill(out Border dot, out TextBlock text)
    {
        dot = new Border
        {
            Width = 6,
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = AppTheme.SuccessBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        };
        text = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.SuccessBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
        };
        return new Border
        {
            Background = AppTheme.SuccessSoftBrush,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(9, 3, 10, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { dot, text },
            },
            SnapsToDevicePixels = true,
        };
    }

    private static void StyleStatusPill(Border pill, Border dot, TextBlock text, string message, Brush foreground, Brush background)
    {
        pill.Background = background;
        dot.Background = foreground;
        text.Foreground = foreground;
        text.Text = message;
        AutomationProperties.SetName(pill, message);
    }

    private static TextBlock CreateHint(string text, double marginTop = 5, double marginBottom = 4, bool small = false) => new()
    {
        Text = text,
        FontFamily = AppTheme.FontFamily,
        Foreground = AppTheme.MutedBrush,
        FontSize = small ? 12 : 12,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, marginTop, 0, marginBottom),
        LineHeight = 18,
    };

    private static UIElement CreateQuickRefRow(IReadOnlyList<string> keys, string description)
    {
        var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(98) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var keysPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        for (int i = 0; i < keys.Count; i++)
        {
            if (i > 0)
            {
                keysPanel.Children.Add(new TextBlock
                {
                    Text = "+",
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(3, 0, 3, 0),
                });
            }

            keysPanel.Children.Add(AppTheme.CreateSmallKeycap(keys[i]));
        }

        Grid.SetColumn(keysPanel, 0);
        row.Children.Add(keysPanel);
        var desc = new TextBlock
        {
            Text = description,
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            Foreground = AppTheme.TextSecondaryBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(desc, 1);
        row.Children.Add(desc);
        return row;
    }

    private static ControlTemplate BuildFlatIconButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty, new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        template.VisualTree = border;
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("NeutralHover")) { TargetName = "border" });
        template.Triggers.Add(hover);
        var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        pressed.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("NeutralPressed")) { TargetName = "border" });
        template.Triggers.Add(pressed);
        return template;
    }

    private static Button CreateStepperButton(string glyph, string automationName, Action onClick)
    {
        var button = new Button
        {
            Content = glyph,
            Width = 28,
            Height = 30,
            FontFamily = AppTheme.FontFamily,
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.MutedBrush,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            Template = BuildFlatIconButtonTemplate(),
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(button, automationName);
        button.Click += (_, _) => onClick();
        return button;
    }

    private TextBox CreateTextBox(string automationName)
    {
        var box = new TextBox { MaxLength = 512 };
        AppTheme.StyleTextBox(box);
        AutomationProperties.SetName(box, automationName);
        return box;
    }

    private CheckBox CreateCheckBox(string automationName, bool isChecked)
    {
        var box = new CheckBox
        {
            IsChecked = isChecked,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        AppTheme.StyleToggleSwitch(box);
        AutomationProperties.SetName(box, automationName);
        return box;
    }

    private static string GetVersion() =>
        typeof(SettingsWindow).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            is [System.Reflection.AssemblyInformationalVersionAttribute info] && !string.IsNullOrWhiteSpace(info.InformationalVersion)
            ? info.InformationalVersion.Split('+')[0]
            : AppBrand.Version;

    // ------------------------------------------------------------------ 分类切换

    private void SelectPage(SettingsPage page, bool focusPrimary)
    {
        if (page != SettingsPage.Appearance && _fontPopup.IsOpen)
        {
            _fontPopup.IsOpen = false;
        }

        _currentPage = page;
        int selected = (int)page;
        for (int i = 0; i < _pageViews.Length; i++)
        {
            _pageViews[i].Visibility = i == selected ? Visibility.Visible : Visibility.Collapsed;
            AppTheme.SetNavigationActive(_navButtons[i], i == selected);
        }

        _pageTitle.Text = PageMeta[selected].Title;
        _pageSubtitle.Text = PageMeta[selected].Subtitle;
        _pageIconPath.Data = Geometry.Parse(PageMeta[selected].IconPath);
        _pageIconPath.Stroke = AppTheme.AccentBrush;
        AutomationProperties.SetName(_pageTitle, Loc.F($"页面标题 {PageMeta[selected].Title}"));
        if (page == SettingsPage.Save)
        {
            UpdateFileNameTemplatePreview();
        }

        if (focusPrimary)
        {
            switch (page)
            {
                case SettingsPage.Hotkey:
                    _hotkeyBox.Focus();
                    break;
                case SettingsPage.Save:
                    _saveDirBox.Focus();
                    break;
                case SettingsPage.Switches:
                    _thresholdBox.Focus();
                    break;
                case SettingsPage.Appearance:
                    _fontBox.Focus();
                    break;
            }
        }
    }

    // ------------------------------------------------------------------ 热键键帽 / 实时探测

    private void OnHotkeyTextChanged(object? sender, TextChangedEventArgs e)
    {
        RefreshKeycaps();
        if (!_recording)
        {
            ValidateAllHotkeys();
        }
    }

    private void OnFullscreenHotkeyTextChanged(object? sender, TextChangedEventArgs e)
    {
        RefreshFullscreenKeycaps();
        if (!_recording)
        {
            ValidateAllHotkeys();
        }
    }

    private void OnFixedRegionHotkeyTextChanged(object? sender, TextChangedEventArgs e)
    {
        RefreshFixedRegionKeycaps();
        if (!_recording)
        {
            ValidateAllHotkeys();
        }
    }

    private void OnGifHotkeyTextChanged(object? sender, TextChangedEventArgs e)
    {
        RefreshGifKeycaps();
        if (!_recording)
        {
            ValidateAllHotkeys();
        }
    }

    private void UpdateHotkeyInputVisibility()
    {
        _hotkeyBox.Opacity = (_hotkeyBox.IsKeyboardFocused && !_recording) ? 1 : 0;
    }

    private void RefreshKeycaps()
    {
        if (_keycapPanel is null)
        {
            return;
        }

        _keycapPanel.Children.Clear();
        string raw = _hotkeyBox.Text.Trim();
        if (raw.Length == 0)
        {
            _keycapPanel.Children.Add(AppTheme.CreateKeycap(_recording && !_recordingFullscreen && !_recordingFixedRegion && FindRecordingQuickRow() is null ? Loc.T("按下组合键…") : Loc.T("未设置"), 13, 44, 96, 12));
            return;
        }

        IReadOnlyList<string> tokens;
        if (HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _))
        {
            tokens = parsed.ToDisplayString().Split('+', StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            tokens = new[] { raw };
        }

        for (int i = 0; i < tokens.Count; i++)
        {
            if (i > 0)
            {
                _keycapPanel.Children.Add(new TextBlock
                {
                    Text = "+",
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(7, 0, 7, 0),
                });
            }

            string token = tokens[i];
            double fontSize = token.Length > 5 ? 12 : token.Length > 2 ? 15 : 17;
            double padding = token.Length > 3 ? 10 : 16;
            Border keycap = AppTheme.CreateKeycap(token, fontSize, 44, 52, padding);
            keycap.MaxWidth = 170;
            _keycapPanel.Children.Add(keycap);
        }
    }

    private void RefreshFullscreenKeycaps()
    {
        if (_fullscreenKeycapPanel is null)
        {
            return;
        }

        _fullscreenKeycapPanel.Children.Clear();
        string raw = _fullscreenHotkeyBox.Text.Trim();
        if (raw.Length == 0)
        {
            _fullscreenKeycapPanel.Children.Add(AppTheme.CreateKeycap(_recording && _recordingFullscreen ? Loc.T("按下组合键…") : Loc.T("未设置（已禁用）"), 13, 44, 118, 12));
            return;
        }

        IReadOnlyList<string> tokens;
        if (HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _))
        {
            tokens = parsed.ToDisplayString().Split('+', StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            tokens = new[] { raw };
        }

        for (int i = 0; i < tokens.Count; i++)
        {
            if (i > 0)
            {
                _fullscreenKeycapPanel.Children.Add(new TextBlock
                {
                    Text = "+",
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(7, 0, 7, 0),
                });
            }

            string token = tokens[i];
            double fontSize = token.Length > 5 ? 12 : token.Length > 2 ? 15 : 17;
            double padding = token.Length > 3 ? 10 : 16;
            Border keycap = AppTheme.CreateKeycap(token, fontSize, 44, 52, padding);
            keycap.MaxWidth = 170;
            _fullscreenKeycapPanel.Children.Add(keycap);
        }
    }

    private void RefreshFixedRegionKeycaps()
    {
        if (_fixedRegionKeycapPanel is null)
        {
            return;
        }

        _fixedRegionKeycapPanel.Children.Clear();
        string raw = _fixedRegionHotkeyBox.Text.Trim();
        if (raw.Length == 0)
        {
            _fixedRegionKeycapPanel.Children.Add(AppTheme.CreateKeycap(_recording && _recordingFixedRegion ? Loc.T("按下组合键…") : Loc.T("未设置（已禁用）"), 13, 44, 118, 12));
            return;
        }

        IReadOnlyList<string> tokens;
        if (HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _))
        {
            tokens = parsed.ToDisplayString().Split('+', StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            tokens = new[] { raw };
        }

        for (int i = 0; i < tokens.Count; i++)
        {
            if (i > 0)
            {
                _fixedRegionKeycapPanel.Children.Add(new TextBlock
                {
                    Text = "+",
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(7, 0, 7, 0),
                });
            }

            string token = tokens[i];
            double fontSize = token.Length > 5 ? 12 : token.Length > 2 ? 15 : 17;
            double padding = token.Length > 3 ? 10 : 16;
            Border keycap = AppTheme.CreateKeycap(token, fontSize, 44, 52, padding);
            keycap.MaxWidth = 170;
            _fixedRegionKeycapPanel.Children.Add(keycap);
        }
    }

    private void RefreshGifKeycaps()
    {
        if (_gifKeycapPanel is null)
        {
            return;
        }

        _gifKeycapPanel.Children.Clear();
        string raw = _gifHotkeyBox.Text.Trim();
        if (raw.Length == 0)
        {
            _gifKeycapPanel.Children.Add(AppTheme.CreateKeycap(_recording && _recordingGif ? Loc.T("按下组合键…") : Loc.T("未设置（已禁用）"), 13, 44, 118, 12));
            return;
        }

        IReadOnlyList<string> tokens;
        if (HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _))
        {
            tokens = parsed.ToDisplayString().Split('+', StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            tokens = new[] { raw };
        }

        for (int i = 0; i < tokens.Count; i++)
        {
            if (i > 0)
            {
                _gifKeycapPanel.Children.Add(new TextBlock
                {
                    Text = "+",
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(7, 0, 7, 0),
                });
            }

            string token = tokens[i];
            double fontSize = token.Length > 5 ? 12 : token.Length > 2 ? 15 : 17;
            double padding = token.Length > 3 ? 10 : 16;
            Border keycap = AppTheme.CreateKeycap(token, fontSize, 44, 52, padding);
            keycap.MaxWidth = 170;
            _gifKeycapPanel.Children.Add(keycap);
        }
    }

    // ------------------------------------------------------------------ v0.18 快捷动作热键（紧凑 3 行）

    private void InitializeQuickHotkeyRow(int index, HotkeySlot slot, string commandName, string logName, string initialText, string runtimeInitialText, bool initialRegistered)
    {
        var row = new QuickHotkeyRow
        {
            Slot = slot,
            CommandName = commandName,
            LogName = logName,
            InitialRegistered = initialRegistered,
        };
        row.InitialGesture = HotkeyGesture.TryParse(runtimeInitialText, out HotkeyGesture initialGesture, out _)
            ? initialGesture
            : null;

        row.KeycapPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        row.Host = new Grid
        {
            MinWidth = 108,
            MaxWidth = 250,
            Height = 40,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.Host.Children.Add(row.KeycapPanel);
        row.Box = new TextBox
        {
            Height = 38,
            MaxLength = 64,
            Opacity = 0,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            FontSize = 13,
        };
        AppTheme.StyleTextBox(row.Box);
        row.Box.FontSize = 13;
        row.Box.Padding = new Thickness(10, 0, 10, 0);
        row.Box.Text = initialText;
        string uiaLabel = QuickHotkeyUiaLabel(commandName);
        AutomationProperties.SetName(row.Box, Loc.F($"{uiaLabel}输入框"));
        row.Host.Children.Add(row.Box);
        row.Box.GotKeyboardFocus += (_, _) => UpdateQuickHotkeyInputVisibility(row);
        row.Box.LostKeyboardFocus += (_, _) => UpdateQuickHotkeyInputVisibility(row);
        row.Box.TextChanged += (_, _) => OnQuickHotkeyTextChanged(row);

        row.RecordButton = AppTheme.CreateButton(Loc.T("录制"), AppButtonKind.Primary, 76, 36);
        AutomationProperties.SetName(row.RecordButton, Loc.F($"录制{uiaLabel}"));
        AppTheme.SetToolTip(row.RecordButton, Loc.F($"录制“{commandName}”快捷动作的全局热键组合"));
        row.RecordButton.Click += (_, _) => ToggleQuickRecording(row);

        row.ClearButton = AppTheme.CreateButton(Loc.T("清空"), AppButtonKind.Ghost, 56, 36);
        AutomationProperties.SetName(row.ClearButton, Loc.F($"清空{uiaLabel}"));
        AppTheme.SetToolTip(row.ClearButton, Loc.F($"留空以禁用“{commandName}”热键"));
        row.ClearButton.Click += (_, _) => ClearQuickHotkey(row);

        row.StatusPill = CreateStatusPill(out row.StatusPillDot, out row.StatusPillText);

        row.WarningIcon = AppTheme.CreateIcon("M8 2.2 L14.5 13 H1.5 Z M8 6.4 V9.6 M8 11.4 V11.5", 14, AppTheme.DangerBrush, 1.8);
        row.WarningIcon.VerticalAlignment = VerticalAlignment.Top;
        row.WarningIcon.Margin = new Thickness(0, 2, 8, 0);
        row.WarningIcon.Stretch = Stretch.Uniform;
        row.WarningText = new TextBlock
        {
            FontFamily = AppTheme.FontFamily,
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = AppTheme.DangerBrush,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 18,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var bannerContent = new StackPanel { Orientation = Orientation.Horizontal };
        bannerContent.Children.Add(row.WarningIcon);
        bannerContent.Children.Add(row.WarningText);
        row.WarningBorder = new Border
        {
            Background = AppTheme.DangerSoftBrush,
            BorderBrush = AppTheme.DangerBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(10, 6, 10, 6),
            Margin = new Thickness(0, 6, 0, 0),
            Child = bannerContent,
            Visibility = Visibility.Collapsed,
            SnapsToDevicePixels = true,
        };

        _quickRows[index] = row;
    }

    private static string QuickHotkeyUiaLabel(string commandName) =>
        commandName.EndsWith("OCR", StringComparison.Ordinal) ? commandName + Loc.T(" 热键") : commandName + Loc.T("热键");

    private void RefreshQuickKeycaps()
    {
        foreach (QuickHotkeyRow row in _quickRows)
        {
            RefreshQuickKeycap(row);
        }
    }

    private static void RefreshQuickKeycap(QuickHotkeyRow row)
    {
        if (row?.KeycapPanel is null)
        {
            return;
        }

        row.KeycapPanel.Children.Clear();
        string raw = row.Box.Text.Trim();
        if (raw.Length == 0)
        {
            row.KeycapPanel.Children.Add(AppTheme.CreateKeycap(row.Recording ? Loc.T("按下组合键…") : Loc.T("未设置（已禁用）"), 11.5, 40, 108, 11));
            return;
        }

        IReadOnlyList<string> tokens;
        if (HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _))
        {
            tokens = parsed.ToDisplayString().Split('+', StringSplitOptions.RemoveEmptyEntries);
        }
        else
        {
            tokens = new[] { raw };
        }

        for (int i = 0; i < tokens.Count; i++)
        {
            if (i > 0)
            {
                row.KeycapPanel.Children.Add(new TextBlock
                {
                    Text = "+",
                    FontFamily = AppTheme.FontFamily,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = AppTheme.MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(5, 0, 5, 0),
                });
            }

            string token = tokens[i];
            double fontSize = token.Length > 5 ? 10.5 : token.Length > 2 ? 13 : 15;
            double padding = token.Length > 3 ? 8 : 13;
            Border keycap = AppTheme.CreateKeycap(token, fontSize, 40, 46, padding);
            keycap.MaxWidth = 150;
            row.KeycapPanel.Children.Add(keycap);
        }
    }

    private void UpdateQuickHotkeyInputVisibility(QuickHotkeyRow row)
    {
        row.Box.Opacity = (row.Box.IsKeyboardFocused && !_recording) ? 1 : 0;
    }

    private void OnQuickHotkeyTextChanged(QuickHotkeyRow row)
    {
        RefreshQuickKeycap(row);
        if (!_recording)
        {
            ValidateAllHotkeys();
        }
    }

    private void ToggleQuickRecording(QuickHotkeyRow row)
    {
        if (_recording && row.Recording)
        {
            StopRecording(restoreOriginal: false);
            return;
        }

        if (_recording)
        {
            StopRecording(restoreOriginal: true);
        }

        StartRecording(fullscreen: false, fixedRegion: false, quickRow: row);
    }

    private void ClearQuickHotkey(QuickHotkeyRow row)
    {
        if (_recording)
        {
            StopRecording(restoreOriginal: true);
        }

        row.Box.Text = string.Empty;
        ValidateAllHotkeys();
        row.Box.Focus();
    }

    private void SetQuickHotkeyPill(QuickHotkeyRow row, string text, Brush foreground, Brush background) =>
        StyleStatusPill(row.StatusPill, row.StatusPillDot, row.StatusPillText, text, foreground, background);

    private void ShowQuickBanner(QuickHotkeyRow row, string message, bool danger)
    {
        row.WarningBorder.Visibility = Visibility.Visible;
        row.WarningBorder.Background = danger ? AppTheme.DangerSoftBrush : AppTheme.WarningSoftBrush;
        row.WarningBorder.BorderBrush = danger ? AppTheme.DangerBorderBrush : AppTheme.WarningBorderBrush;
        Brush tone = danger ? AppTheme.DangerBrush : AppTheme.WarningBrush;
        row.WarningIcon.Stroke = tone;
        row.WarningText.Foreground = tone;
        row.WarningText.Text = message;
        AutomationProperties.SetName(row.WarningText, message);
    }

    private static void HideQuickBanner(QuickHotkeyRow row)
    {
        row.WarningBorder.Visibility = Visibility.Collapsed;
    }

    // ------------------------------------------------------------------ v0.18 保存格式 / 图片质量

    private void SelectSaveFormat(SaveFormat format)
    {
        if (!Enum.IsDefined(format))
        {
            return;
        }

        _saveFormat = format;
        UpdateSaveFormatButtonVisuals();
        UpdateSaveFormatHints();
        UpdateFileNameTemplatePreview();
        AppLog.Info($"settings save-format selected={SaveFormats.ToSettingsValue(format)}");
    }

    private void SelectImageQuality(ImageQuality quality)
    {
        if (!Enum.IsDefined(quality))
        {
            return;
        }

        _imageQuality = quality;
        UpdateImageQualityButtonVisuals();
        UpdateSaveFormatHints();
        AppLog.Info($"settings image-quality selected={ImageQualities.ToSettingsValue(quality)}");
    }

    private void UpdateSaveFormatButtonVisuals() => ApplySegmentState(_saveFormatButtons, _saveFormat);

    private void UpdateImageQualityButtonVisuals() => ApplySegmentState(_imageQualityButtons, _imageQuality);

    private void UpdateSaveFormatHints()
    {
        if (_saveFormatHint is null || _imageQualityHint is null)
        {
            return;
        }

        string formatName = SaveFormats.GetDisplayName(_saveFormat);
        string extension = SaveFormats.GetExtension(_saveFormat);
        string formatDetail = _saveFormat switch
        {
            SaveFormat.Png => Loc.T("无损压缩，保留透明通道；图片质量档位不生效"),
            SaveFormat.Jpg => Loc.T("有损压缩，透明像素合成到白色背景；按图片质量档位编码"),
            _ => Loc.T("有损压缩，保留透明通道；按图片质量档位编码"),
        };
        _saveFormatHint.Text = Loc.F($"当前：{formatName}（{extension}）· {formatDetail}。Ctrl+S / 保存对话框 / 自动保存 / 快捷动作“截图并保存”按此格式；历史记录与剪贴板始终为 PNG。");
        int level = ImageQualities.GetLevel(_imageQuality);
        string qualityEffect = _saveFormat == SaveFormat.Png
            ? Loc.T("当前为 PNG（无损），质量档位不生效；切换 JPG / WebP 后生效")
            : Loc.F($"当前 {formatName} 按质量 {level} 编码");
        _imageQualityHint.Text = Loc.F($"低 65 / 中 80（默认）/ 高 92 · 当前：{ImageQualities.GetDisplayName(_imageQuality)}（{level}）· {qualityEffect}。");
        AutomationProperties.SetName(_saveFormatHint, _saveFormatHint.Text);
        AutomationProperties.SetName(_imageQualityHint, _imageQualityHint.Text);
    }

    private void UpdateFixedRegionValueText()
    {
        if (_fixedRegionValueText is null)
        {
            return;
        }

        if (_fixedRegion is PixelRect region)
        {
            _fixedRegionValueText.Text = Loc.F($"当前固定区域：{FixedRegionRules.Format(region)}");
            AutomationProperties.SetName(_fixedRegionValueText, Loc.F($"当前固定区域 {FixedRegionRules.Format(region)}"));
        }
        else
        {
            _fixedRegionValueText.Text = Loc.T("当前固定区域：未设置");
            AutomationProperties.SetName(_fixedRegionValueText, Loc.T("当前固定区域 未设置"));
        }

        if (_clearFixedRegionButton is not null)
        {
            _clearFixedRegionButton.IsEnabled = _fixedRegion is not null;
        }
    }

    private void SelectTextSize(TextSize size)
    {
        if (!Enum.IsDefined(size))
        {
            return;
        }

        _textSize = size;
        UpdateTextStyleButtonVisuals();
        AppLog.Info($"settings text-size selected={TextStyles.ToSettingsValue(size)}");
    }

    private void SelectTextBackground(TextBackground background)
    {
        if (!Enum.IsDefined(background))
        {
            return;
        }

        _textBackground = background;
        UpdateTextStyleButtonVisuals();
        AppLog.Info($"settings text-background selected={TextStyles.ToSettingsValue(background)}");
    }

    private void UpdateTextStyleButtonVisuals()
    {
        foreach ((TextSize size, Button button) in _textSizeButtons)
        {
            StyleSegmentButton(button, size == _textSize);
        }

        foreach ((TextBackground background, Button button) in _textBackgroundButtons)
        {
            StyleSegmentButton(button, background == _textBackground);
        }
    }

    private void SelectWatermarkPosition(WatermarkPosition position)
    {
        if (!Enum.IsDefined(position))
        {
            return;
        }

        _watermarkPosition = position;
        UpdateWatermarkButtonVisuals();
        AppLog.Info($"settings watermark-position selected={WatermarkLayout.ToSettingsValue(position)}");
    }

    private void SelectWatermarkOpacity(WatermarkOpacity opacity)
    {
        if (!Enum.IsDefined(opacity))
        {
            return;
        }

        _watermarkOpacity = opacity;
        UpdateWatermarkButtonVisuals();
        AppLog.Info($"settings watermark-opacity selected={WatermarkLayout.ToSettingsValue(opacity)}");
    }

    private void UpdateWatermarkButtonVisuals()
    {
        foreach ((WatermarkPosition position, Button button) in _watermarkPositionButtons)
        {
            StyleSegmentButton(button, position == _watermarkPosition);
        }

        foreach ((WatermarkOpacity opacity, Button button) in _watermarkOpacityButtons)
        {
            StyleSegmentButton(button, opacity == _watermarkOpacity);
        }
    }

    private void SelectOcrLanguage(OcrLanguageMode language)
    {
        if (!Enum.IsDefined(language))
        {
            return;
        }

        _ocrLanguage = language;
        UpdateOcrLanguageButtonVisuals();
        AppLog.Info($"settings ocr-language selected={OcrLanguageModes.ToSettingsValue(language)}");
    }

    private void UpdateOcrLanguageButtonVisuals()
    {
        foreach ((OcrLanguageMode language, Button button) in _ocrLanguageButtons)
        {
            StyleSegmentButton(button, language == _ocrLanguage);
        }
    }

    private void SelectCustomCommandTrigger(CustomCommandTrigger trigger)
    {
        if (!Enum.IsDefined(trigger))
        {
            return;
        }

        _customCommandTrigger = trigger;
        UpdateCustomCommandTriggerVisuals();
        AppLog.Info($"settings custom-command-trigger selected={ActionTriggers.ToSettingsValue(trigger)}");
    }

    private void UpdateCustomCommandTriggerVisuals() => ApplySegmentState(_customCommandTriggerButtons, _customCommandTrigger);

    private void SelectImageHostTrigger(ImageHostTrigger trigger)
    {
        if (!Enum.IsDefined(trigger))
        {
            return;
        }

        _imageHostTrigger = trigger;
        UpdateImageHostTriggerVisuals();
        AppLog.Info($"settings image-host-trigger selected={ActionTriggers.ToSettingsValue(trigger)}");
    }

    private void UpdateImageHostTriggerVisuals() => ApplySegmentState(_imageHostTriggerButtons, _imageHostTrigger);

    private void SelectThemeMode(AppThemeMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            return;
        }

        if (_recording)
        {
            StopRecording(restoreOriginal: true);
        }

        _themeMode = mode;
        UpdateThemeButtonVisuals();
        AppLog.Info($"settings theme-mode selected={AppThemeModes.ToSettingsValue(mode)}");
        // v0.24：切换外观主题立即预览（不写盘）；取消/关闭时由 App 还原已保存主题。
        _previewTheme?.Invoke(mode);
    }

    private void UpdateThemeButtonVisuals() => ApplySegmentState(_themeButtons, _themeMode);

    private void SelectUiLanguage(UiLanguage language)
    {
        if (!Enum.IsDefined(language))
        {
            return;
        }

        if (_recording)
        {
            StopRecording(restoreOriginal: true);
        }

        _uiLanguage = language;
        UpdateUiLanguageButtonVisuals();
        AppLog.Info($"settings ui-language selected={UiLanguages.ToSettingsValue(language)}");
        if (language == Loc.Language)
        {
            return;
        }

        // v0.24：切换界面语言立即预览。设置窗口全部文案在构造时本地化，这里保存草稿/页面/滚动/位置状态后关闭，
        // 由 App 切换全局语言、刷新其它已打开窗口并以草稿重开设置窗口（不改写 settings.json）。
        PendingRestartState = CaptureRestartState();
        RequestedPreviewLanguage = language;
        Close();
    }

    private void UpdateUiLanguageButtonVisuals() => ApplySegmentState(_uiLanguageButtons, _uiLanguage);

    private void SelectGifFps(int fps)
    {
        if (!AppSettings.IsValidGifFps(fps))
        {
            return;
        }

        _gifFps = fps;
        UpdateGifOptionButtonVisuals();
        AppLog.Info($"settings gif-fps selected={fps}");
    }

    private void SelectGifMaxSeconds(int seconds)
    {
        if (!AppSettings.IsValidGifMaxSeconds(seconds))
        {
            return;
        }

        _gifMaxSeconds = seconds;
        UpdateGifOptionButtonVisuals();
        AppLog.Info($"settings gif-max-seconds selected={seconds}");
    }

    private void SelectGifScale(int scalePercent)
    {
        if (!AppSettings.IsValidGifScalePercent(scalePercent))
        {
            return;
        }

        _gifScalePercent = scalePercent;
        UpdateGifOptionButtonVisuals();
        AppLog.Info($"settings gif-scale selected={scalePercent}");
    }

    private void UpdateGifOptionButtonVisuals()
    {
        ApplySegmentState(_gifFpsButtons, _gifFps);
        ApplySegmentState(_gifMaxSecondsButtons, _gifMaxSeconds);
        ApplySegmentState(_gifScaleButtons, _gifScalePercent);
    }

    private static void StyleSegmentButton(Button button, bool active)
    {
        button.Background = active ? AppTheme.AccentGradientBrush : AppTheme.SurfaceBrush;
        button.Foreground = active ? Brushes.White : AppTheme.TextSecondaryBrush;
        button.BorderBrush = active ? Brushes.Transparent : AppTheme.BorderStrongBrush;
        button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;
        AutomationProperties.SetHelpText(button, active ? Loc.T("已选中") : string.Empty);
    }

    private void SetHotkeyPill(string text, Brush foreground, Brush background) =>
        StyleStatusPill(_hotkeyStatusPill, _hotkeyStatusPillDot, _hotkeyStatusPillText, text, foreground, background);

    private void SetFullscreenHotkeyPill(string text, Brush foreground, Brush background) =>
        StyleStatusPill(_fullscreenStatusPill, _fullscreenStatusPillDot, _fullscreenStatusPillText, text, foreground, background);

    private void SetFixedRegionHotkeyPill(string text, Brush foreground, Brush background) =>
        StyleStatusPill(_fixedRegionStatusPill, _fixedRegionStatusPillDot, _fixedRegionStatusPillText, text, foreground, background);

    private void SetGifHotkeyPill(string text, Brush foreground, Brush background) =>
        StyleStatusPill(_gifStatusPill, _gifStatusPillDot, _gifStatusPillText, text, foreground, background);

    private void ValidateAllHotkeys()
    {
        if (_recording)
        {
            return;
        }

        ValidateHotkey();
        ValidateFullscreenHotkey();
        ValidateFixedRegionHotkey();
        ValidateGifHotkey();
        foreach (QuickHotkeyRow row in _quickRows)
        {
            ValidateQuickHotkey(row);
        }

        _saveButton.IsEnabled = _hotkeyAvailable && _fullscreenHotkeyAvailable && _fixedRegionHotkeyAvailable && _gifHotkeyAvailable && _quickRows.All(r => r.Available);
    }

    /// <summary>检查指定槽位当前热键是否与其它五个热键框中的任一有效值相同（六个热键两两不得重复）。</summary>
    private HotkeyConflict? FindConflictAgainstAll(HotkeySlot slot, HotkeyGesture own)
    {
        (HotkeySlot Slot, string Text)[] entries =
        {
            (HotkeySlot.Primary, _hotkeyBox?.Text ?? string.Empty),
            (HotkeySlot.Fullscreen, _fullscreenHotkeyBox?.Text ?? string.Empty),
            (HotkeySlot.FixedRegion, _fixedRegionHotkeyBox?.Text ?? string.Empty),
            (HotkeySlot.QuickSave, _quickRows[0]?.Box.Text ?? string.Empty),
            (HotkeySlot.QuickPin, _quickRows[1]?.Box.Text ?? string.Empty),
            (HotkeySlot.QuickOcr, _quickRows[2]?.Box.Text ?? string.Empty),
            (HotkeySlot.Gif, _gifHotkeyBox?.Text ?? string.Empty),
        };
        foreach ((HotkeySlot otherSlot, string text) in entries)
        {
            if (otherSlot == slot)
            {
                continue;
            }

            if (!HotkeyGesture.TryParse(text.Trim(), out HotkeyGesture other, out _) || other != own)
            {
                continue;
            }

            HotkeySlot first = (int)otherSlot < (int)slot ? otherSlot : slot;
            HotkeySlot second = (int)otherSlot < (int)slot ? slot : otherSlot;
            string message = Loc.F($"{HotkeySetRules.GetSlotDisplayName(second)}不能与{HotkeySetRules.GetSlotDisplayName(first)}相同（{own.ToDisplayString()}）。");
            return new HotkeyConflict(first, second, own, message);
        }

        return null;
    }

    private static HotkeySlot OtherSlot(HotkeyConflict conflict, HotkeySlot slot) =>
        conflict.First == slot ? conflict.Second : conflict.First;

    private void ValidateFullscreenHotkey()
    {
        if (_recording)
        {
            return;
        }

        _fullscreenHotkeyAutoDisable = false;
        string text = _fullscreenHotkeyBox.Text.Trim();
        if (text.Length == 0)
        {
            _fullscreenHotkeyAvailable = true;
            HideFullscreenBanner();
            SetFullscreenHotkeyPill(Loc.T("已禁用 · 不注册"), AppTheme.MutedBrush, AppTheme.ChipBackgroundBrush);
            return;
        }

        if (!HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out string parseError))
        {
            _fullscreenHotkeyAvailable = false;
            ShowFullscreenBanner(Loc.F($"全屏热键无效：{parseError}。") + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetFullscreenHotkeyPill(Loc.T("热键无效 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        HotkeyConflict? conflict = FindConflictAgainstAll(HotkeySlot.Fullscreen, gesture);
        if (conflict is not null)
        {
            _fullscreenHotkeyAvailable = false;
            ShowFullscreenBanner(conflict.Message + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetFullscreenHotkeyPill(Loc.F($"与{HotkeySetRules.GetSlotShortName(OtherSlot(conflict, HotkeySlot.Fullscreen))}冲突 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        string display = gesture.ToDisplayString();
        bool sameAsInitial = _initialFullscreenGesture is HotkeyGesture initial && gesture == initial;
        if (_initialFullscreenRegistered && sameAsInitial)
        {
            _fullscreenHotkeyAvailable = true;
            HideFullscreenBanner();
            SetFullscreenHotkeyPill(Loc.T("已注册 · 可正常使用"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            return;
        }

        HotkeyProbeResult probe = HotkeyProbe.Probe(gesture);
        AppLog.Info($"fullscreen-hotkey probe gesture={display} available={probe.Available} err={probe.Error} sameAsInitial={sameAsInitial} initialRegistered={_initialFullscreenRegistered}");

        if (probe.Available)
        {
            _fullscreenHotkeyAvailable = true;
            if (sameAsInitial && !_initialFullscreenRegistered)
            {
                ShowFullscreenBanner(Loc.F($"当前全屏热键 {display} 尚未注册成功（此前可能被占用）；当前已可用，点击“保存”将重新注册。"), danger: false);
                SetFullscreenHotkeyPill(Loc.T("当前可用 · 待保存"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
            }
            else
            {
                HideFullscreenBanner();
                SetFullscreenHotkeyPill(Loc.T("可用 · 点击保存生效"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            }

            return;
        }

        // v0.24：打开设置时即已占用/未注册成功且用户未改动的槽位不再卡住保存；保存时自动留空禁用并提示。
        if (HotkeyOccupancyRules.IsInitialUnavailableUnchanged(_initialFullscreenRegistered, _initialFullscreenGesture, gesture, probe.Available))
        {
            _fullscreenHotkeyAvailable = true;
            _fullscreenHotkeyAutoDisable = true;
            ShowFullscreenBanner(Loc.F($"当前全屏热键 {display} 被占用，无法注册；保存时将自动禁用该热键并留空，其它设置仍可正常保存。可更换可用热键。"), danger: false);
            SetFullscreenHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        _fullscreenHotkeyAvailable = false;
        string message = Loc.F($"全屏热键 {display} 已被其他程序占用（{HotkeyProbe.DescribeError(probe.Error)}），请更换可用热键，或点击“清空”后保存。");
        ShowFullscreenBanner(message, danger: true);
        SetFullscreenHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
    }

    private void ValidateFixedRegionHotkey()
    {
        if (_recording)
        {
            return;
        }

        _fixedRegionHotkeyAutoDisable = false;
        string text = _fixedRegionHotkeyBox.Text.Trim();
        if (text.Length == 0)
        {
            _fixedRegionHotkeyAvailable = true;
            HideFixedRegionBanner();
            SetFixedRegionHotkeyPill(Loc.T("已禁用 · 不注册"), AppTheme.MutedBrush, AppTheme.ChipBackgroundBrush);
            return;
        }

        if (!HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out string parseError))
        {
            _fixedRegionHotkeyAvailable = false;
            ShowFixedRegionBanner(Loc.F($"固定区域热键无效：{parseError}。") + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetFixedRegionHotkeyPill(Loc.T("热键无效 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        HotkeyConflict? conflict = FindConflictAgainstAll(HotkeySlot.FixedRegion, gesture);
        if (conflict is not null)
        {
            _fixedRegionHotkeyAvailable = false;
            ShowFixedRegionBanner(conflict.Message + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetFixedRegionHotkeyPill(Loc.F($"与{HotkeySetRules.GetSlotShortName(OtherSlot(conflict, HotkeySlot.FixedRegion))}冲突 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        string display = gesture.ToDisplayString();
        bool sameAsInitial = _initialFixedRegionGesture is HotkeyGesture initial && gesture == initial;
        if (_initialFixedRegionRegistered && sameAsInitial)
        {
            _fixedRegionHotkeyAvailable = true;
            HideFixedRegionBanner();
            SetFixedRegionHotkeyPill(Loc.T("已注册 · 可正常使用"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            return;
        }

        HotkeyProbeResult probe = HotkeyProbe.Probe(gesture);
        AppLog.Info($"fixed-region-hotkey probe gesture={display} available={probe.Available} err={probe.Error} sameAsInitial={sameAsInitial} initialRegistered={_initialFixedRegionRegistered}");

        if (probe.Available)
        {
            _fixedRegionHotkeyAvailable = true;
            if (sameAsInitial && !_initialFixedRegionRegistered)
            {
                ShowFixedRegionBanner(Loc.F($"当前固定区域热键 {display} 尚未注册成功（此前可能被占用）；当前已可用，点击“保存”将重新注册。"), danger: false);
                SetFixedRegionHotkeyPill(Loc.T("当前可用 · 待保存"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
            }
            else
            {
                HideFixedRegionBanner();
                SetFixedRegionHotkeyPill(Loc.T("可用 · 点击保存生效"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            }

            return;
        }

        // v0.24：打开设置时即已占用/未注册成功且用户未改动的槽位不再卡住保存；保存时自动留空禁用并提示。
        if (HotkeyOccupancyRules.IsInitialUnavailableUnchanged(_initialFixedRegionRegistered, _initialFixedRegionGesture, gesture, probe.Available))
        {
            _fixedRegionHotkeyAvailable = true;
            _fixedRegionHotkeyAutoDisable = true;
            ShowFixedRegionBanner(Loc.F($"当前固定区域热键 {display} 被占用，无法注册；保存时将自动禁用该热键并留空，其它设置仍可正常保存。可更换可用热键。"), danger: false);
            SetFixedRegionHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        _fixedRegionHotkeyAvailable = false;
        string message = Loc.F($"固定区域热键 {display} 已被其他程序占用（{HotkeyProbe.DescribeError(probe.Error)}），请更换可用热键，或点击“清空”后保存。");
        ShowFixedRegionBanner(message, danger: true);
        SetFixedRegionHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
    }

    private void ValidateGifHotkey()
    {
        if (_recording)
        {
            return;
        }

        _gifHotkeyAutoDisable = false;
        string text = _gifHotkeyBox.Text.Trim();
        if (text.Length == 0)
        {
            _gifHotkeyAvailable = true;
            HideGifBanner();
            SetGifHotkeyPill(Loc.T("已禁用 · 不注册"), AppTheme.MutedBrush, AppTheme.ChipBackgroundBrush);
            return;
        }

        if (!HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out string parseError))
        {
            _gifHotkeyAvailable = false;
            ShowGifBanner(Loc.F($"GIF 录屏热键无效：{parseError}。") + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetGifHotkeyPill(Loc.T("热键无效 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        HotkeyConflict? conflict = FindConflictAgainstAll(HotkeySlot.Gif, gesture);
        if (conflict is not null)
        {
            _gifHotkeyAvailable = false;
            ShowGifBanner(conflict.Message + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetGifHotkeyPill(Loc.F($"与{HotkeySetRules.GetSlotShortName(OtherSlot(conflict, HotkeySlot.Gif))}冲突 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        string display = gesture.ToDisplayString();
        bool sameAsInitial = _initialGifGesture is HotkeyGesture initial && gesture == initial;
        if (_initialGifRegistered && sameAsInitial)
        {
            _gifHotkeyAvailable = true;
            HideGifBanner();
            SetGifHotkeyPill(Loc.T("已注册 · 可正常使用"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            return;
        }

        HotkeyProbeResult probe = HotkeyProbe.Probe(gesture);
        AppLog.Info($"gif-hotkey probe gesture={display} available={probe.Available} err={probe.Error} sameAsInitial={sameAsInitial} initialRegistered={_initialGifRegistered}");

        if (probe.Available)
        {
            _gifHotkeyAvailable = true;
            if (sameAsInitial && !_initialGifRegistered)
            {
                ShowGifBanner(Loc.F($"当前 GIF 录屏热键 {display} 尚未注册成功（此前可能被占用）；当前已可用，点击“保存”将重新注册。"), danger: false);
                SetGifHotkeyPill(Loc.T("当前可用 · 待保存"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
            }
            else
            {
                HideGifBanner();
                SetGifHotkeyPill(Loc.T("可用 · 点击保存生效"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            }

            return;
        }

        // v0.24：打开设置时即已占用/未注册成功且用户未改动的槽位不再卡住保存；保存时自动留空禁用并提示。
        if (HotkeyOccupancyRules.IsInitialUnavailableUnchanged(_initialGifRegistered, _initialGifGesture, gesture, probe.Available))
        {
            _gifHotkeyAvailable = true;
            _gifHotkeyAutoDisable = true;
            ShowGifBanner(Loc.F($"当前 GIF 录屏热键 {display} 被占用，无法注册；保存时将自动禁用该热键并留空，其它设置仍可正常保存。可更换可用热键。"), danger: false);
            SetGifHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        _gifHotkeyAvailable = false;
        string message = Loc.F($"GIF 录屏热键 {display} 已被其他程序占用（{HotkeyProbe.DescribeError(probe.Error)}），请更换可用热键，或点击“清空”后保存。");
        ShowGifBanner(message, danger: true);
        SetGifHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
    }

    private void ValidateQuickHotkey(QuickHotkeyRow row)
    {
        if (_recording)
        {
            return;
        }

        row.AutoDisable = false;
        string text = row.Box.Text.Trim();
        if (text.Length == 0)
        {
            row.Available = true;
            HideQuickBanner(row);
            SetQuickHotkeyPill(row, Loc.T("已禁用 · 不注册"), AppTheme.MutedBrush, AppTheme.ChipBackgroundBrush);
            return;
        }

        if (!HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out string parseError))
        {
            row.Available = false;
            ShowQuickBanner(row, Loc.F($"{row.CommandName}热键无效：{parseError}。") + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetQuickHotkeyPill(row, Loc.T("热键无效 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        HotkeyConflict? conflict = FindConflictAgainstAll(row.Slot, gesture);
        if (conflict is not null)
        {
            row.Available = false;
            ShowQuickBanner(row, conflict.Message + Loc.T("请更换可用热键，或点击“清空”后保存。"), danger: true);
            SetQuickHotkeyPill(row, Loc.F($"与{HotkeySetRules.GetSlotShortName(OtherSlot(conflict, row.Slot))}冲突 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        string display = gesture.ToDisplayString();
        bool sameAsInitial = row.InitialGesture is HotkeyGesture initial && gesture == initial;
        if (row.InitialRegistered && sameAsInitial)
        {
            row.Available = true;
            HideQuickBanner(row);
            SetQuickHotkeyPill(row, Loc.T("已注册 · 可正常使用"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            return;
        }

        HotkeyProbeResult probe = HotkeyProbe.Probe(gesture);
        AppLog.Info($"{row.LogName} probe gesture={display} available={probe.Available} err={probe.Error} sameAsInitial={sameAsInitial} initialRegistered={row.InitialRegistered}");

        if (probe.Available)
        {
            row.Available = true;
            if (sameAsInitial && !row.InitialRegistered)
            {
                ShowQuickBanner(row, Loc.F($"当前{row.CommandName}热键 {display} 尚未注册成功（此前可能被占用）；当前已可用，点击“保存”将重新注册。"), danger: false);
                SetQuickHotkeyPill(row, Loc.T("当前可用 · 待保存"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
            }
            else
            {
                HideQuickBanner(row);
                SetQuickHotkeyPill(row, Loc.T("可用 · 点击保存生效"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            }

            return;
        }

        // v0.24：打开设置时即已占用/未注册成功且用户未改动的槽位不再卡住保存；保存时自动留空禁用并提示。
        if (HotkeyOccupancyRules.IsInitialUnavailableUnchanged(row.InitialRegistered, row.InitialGesture, gesture, probe.Available))
        {
            row.Available = true;
            row.AutoDisable = true;
            ShowQuickBanner(row, Loc.F($"当前{row.CommandName}热键 {display} 被占用，无法注册；保存时将自动禁用该热键并留空，其它设置仍可正常保存。可更换可用热键。"), danger: false);
            SetQuickHotkeyPill(row, Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            return;
        }

        row.Available = false;
        string message = Loc.F($"{row.CommandName}热键 {display} 已被其他程序占用（{HotkeyProbe.DescribeError(probe.Error)}），请更换可用热键，或点击“清空”后保存。");
        ShowQuickBanner(row, message, danger: true);
        SetQuickHotkeyPill(row, Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
    }

    private void ShowFixedRegionBanner(string message, bool danger)
    {
        _fixedRegionWarningBorder.Visibility = Visibility.Visible;
        _fixedRegionWarningBorder.Background = danger ? AppTheme.DangerSoftBrush : AppTheme.WarningSoftBrush;
        _fixedRegionWarningBorder.BorderBrush = danger ? AppTheme.DangerBorderBrush : AppTheme.WarningBorderBrush;
        Brush tone = danger ? AppTheme.DangerBrush : AppTheme.WarningBrush;
        _fixedRegionWarningIcon.Stroke = tone;
        _fixedRegionWarningText.Foreground = tone;
        _fixedRegionWarningText.Text = message;
        AutomationProperties.SetName(_fixedRegionWarningText, message);
    }

    private void HideFixedRegionBanner()
    {
        _fixedRegionWarningBorder.Visibility = Visibility.Collapsed;
    }

    private void ShowGifBanner(string message, bool danger)
    {
        _gifWarningBorder.Visibility = Visibility.Visible;
        _gifWarningBorder.Background = danger ? AppTheme.DangerSoftBrush : AppTheme.WarningSoftBrush;
        _gifWarningBorder.BorderBrush = danger ? AppTheme.DangerBorderBrush : AppTheme.WarningBorderBrush;
        Brush tone = danger ? AppTheme.DangerBrush : AppTheme.WarningBrush;
        _gifWarningIcon.Stroke = tone;
        _gifWarningText.Foreground = tone;
        _gifWarningText.Text = message;
        AutomationProperties.SetName(_gifWarningText, message);
    }

    private void HideGifBanner()
    {
        _gifWarningBorder.Visibility = Visibility.Collapsed;
    }

    private void ShowFullscreenBanner(string message, bool danger)
    {
        _fullscreenWarningBorder.Visibility = Visibility.Visible;
        _fullscreenWarningBorder.Background = danger ? AppTheme.DangerSoftBrush : AppTheme.WarningSoftBrush;
        _fullscreenWarningBorder.BorderBrush = danger ? AppTheme.DangerBorderBrush : AppTheme.WarningBorderBrush;
        Brush tone = danger ? AppTheme.DangerBrush : AppTheme.WarningBrush;
        _fullscreenWarningIcon.Stroke = tone;
        _fullscreenWarningText.Foreground = tone;
        _fullscreenWarningText.Text = message;
        AutomationProperties.SetName(_fullscreenWarningText, message);
    }

    private void HideFullscreenBanner()
    {
        _fullscreenWarningBorder.Visibility = Visibility.Collapsed;
    }

    private void SelectDelaySeconds(int seconds)
    {
        if (!AppSettings.IsValidCaptureDelay(seconds))
        {
            return;
        }

        _delaySeconds = seconds;
        UpdateDelayButtonVisuals();
        AppLog.Info($"settings delay selected={seconds}");
    }

    private void UpdateDelayButtonVisuals()
    {
        foreach ((int seconds, Button button) in _delayButtons)
        {
            bool active = seconds == _delaySeconds;
            button.Background = active ? AppTheme.AccentGradientBrush : AppTheme.SurfaceBrush;
            button.Foreground = active ? Brushes.White : AppTheme.TextSecondaryBrush;
            button.BorderBrush = active ? Brushes.Transparent : AppTheme.BorderStrongBrush;
            button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;
            AutomationProperties.SetHelpText(button, active ? Loc.T("已选中") : string.Empty);
        }
    }

    private void SelectMosaicStyle(MosaicStyle style)
    {
        if (!Enum.IsDefined(style))
        {
            return;
        }

        _mosaicStyle = style;
        UpdateMosaicButtonVisuals();
        AppLog.Info($"settings mosaic-style selected={MosaicModes.ToSettingsValue(style)}");
    }

    private void SelectMosaicSize(MosaicSize size)
    {
        if (!Enum.IsDefined(size))
        {
            return;
        }

        _mosaicSize = size;
        UpdateMosaicButtonVisuals();
        AppLog.Info($"settings mosaic-size selected={MosaicModes.ToSettingsValue(size)}");
    }

    private void UpdateMosaicButtonVisuals()
    {
        ApplySegmentState(_mosaicStyleButtons, _mosaicStyle);
        ApplySegmentState(_mosaicSizeButtons, _mosaicSize);
    }

    private static void ApplySegmentState<T>(Dictionary<T, Button> buttons, T selected) where T : struct
    {
        foreach ((T value, Button button) in buttons)
        {
            bool active = EqualityComparer<T>.Default.Equals(value, selected);
            button.Background = active ? AppTheme.AccentGradientBrush : AppTheme.SurfaceBrush;
            button.Foreground = active ? Brushes.White : AppTheme.TextSecondaryBrush;
            button.BorderBrush = active ? Brushes.Transparent : AppTheme.BorderStrongBrush;
            button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Medium;
            AutomationProperties.SetHelpText(button, active ? Loc.T("已选中") : string.Empty);
        }
    }

    private void ValidateHotkey()
    {
        if (_recording)
        {
            return;
        }

        string text = _hotkeyBox.Text.Trim();
        if (!HotkeyGesture.TryParse(text, out HotkeyGesture gesture, out string parseError))
        {
            _hotkeyAvailable = false;
            ShowHotkeyBanner(Loc.F($"热键无效：{parseError}。") + Loc.T("请更换可用热键。"), danger: true);
            SetHotkeyPill(Loc.T("热键无效 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            _saveButton.IsEnabled = false;
            return;
        }

        HotkeyConflict? conflict = FindConflictAgainstAll(HotkeySlot.Primary, gesture);
        if (conflict is not null)
        {
            _hotkeyAvailable = false;
            ShowHotkeyBanner(conflict.Message + Loc.T("请更换可用热键。"), danger: true);
            SetHotkeyPill(Loc.F($"与{HotkeySetRules.GetSlotShortName(OtherSlot(conflict, HotkeySlot.Primary))}冲突 · 无法保存"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            _saveButton.IsEnabled = false;
            return;
        }

        string display = gesture.ToDisplayString();
        if (_initialHotkeyRegistered && gesture == _initialHotkeyGesture)
        {
            _hotkeyAvailable = true;
            HideHotkeyBanner();
            SetHotkeyPill(Loc.T("已注册 · 可正常使用"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            _saveButton.IsEnabled = true;
            return;
        }

        HotkeyProbeResult probe = HotkeyProbe.Probe(gesture);
        bool sameAsInitial = gesture == _initialHotkeyGesture;
        AppLog.Info($"hotkey probe gesture={display} available={probe.Available} err={probe.Error} sameAsInitial={sameAsInitial} initialRegistered={_initialHotkeyRegistered}");

        if (probe.Available)
        {
            _hotkeyAvailable = true;
            if (sameAsInitial && !_initialHotkeyRegistered)
            {
                ShowHotkeyBanner(Loc.F($"当前热键 {display} 尚未注册成功（此前可能被占用）；当前已可用，点击“保存”将重新注册。"), danger: false);
                SetHotkeyPill(Loc.T("当前可用 · 待保存"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
            }
            else
            {
                HideHotkeyBanner();
                SetHotkeyPill(Loc.T("可用 · 点击保存生效"), AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
            }

            _saveButton.IsEnabled = true;
            return;
        }

        // v0.24：主热键不支持留空（模型要求必填）。打开设置时即被占用且未改动时，不再禁用保存；
        // 保存时保留原热键设置（暂不生效）并提示，其它设置照常保存。
        if (HotkeyOccupancyRules.IsInitialUnavailableUnchanged(_initialHotkeyRegistered, _initialHotkeyGesture, gesture, probe.Available))
        {
            _hotkeyAvailable = true;
            ShowHotkeyBanner(Loc.F($"当前热键 {display} 被占用，无法注册；保存时将保留该热键设置但暂不生效，其它设置仍可正常保存。可更换可用热键。"), danger: false);
            SetHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            _saveButton.IsEnabled = true;
            return;
        }

        _hotkeyAvailable = false;
        string message = Loc.F($"热键 {display} 已被其他程序占用（{HotkeyProbe.DescribeError(probe.Error)}），请更换其他热键。");
        ShowHotkeyBanner(message, danger: true);
        SetHotkeyPill(Loc.T("被占用 · 无法注册"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
        _saveButton.IsEnabled = false;
    }

    private void ShowHotkeyBanner(string message, bool danger)
    {
        _hotkeyWarningBorder.Visibility = Visibility.Visible;
        _hotkeyWarningBorder.Background = danger ? AppTheme.DangerSoftBrush : AppTheme.WarningSoftBrush;
        _hotkeyWarningBorder.BorderBrush = danger ? AppTheme.DangerBorderBrush : AppTheme.WarningBorderBrush;
        Brush tone = danger ? AppTheme.DangerBrush : AppTheme.WarningBrush;
        _hotkeyWarningIcon.Stroke = tone;
        _hotkeyWarningText.Foreground = tone;
        _hotkeyWarningText.Text = message;
        AutomationProperties.SetName(_hotkeyWarningText, message);
    }

    private void HideHotkeyBanner()
    {
        _hotkeyWarningBorder.Visibility = Visibility.Collapsed;
    }

    private void ShowError(string message)
    {
        _errorText.Text = message;
        _errorText.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
    }

    private QuickHotkeyRow? FindRecordingQuickRow()
    {
        foreach (QuickHotkeyRow row in _quickRows)
        {
            if (row.Recording)
            {
                return row;
            }
        }

        return null;
    }

    private void StartRecording(bool fullscreen, bool fixedRegion = false, QuickHotkeyRow? quickRow = null, bool gif = false)
    {
        _recording = true;
        _recordingFullscreen = fullscreen;
        _recordingFixedRegion = fixedRegion;
        _recordingGif = gif;
        if (quickRow is not null)
        {
            quickRow.Recording = true;
            quickRow.BeforeRecording = quickRow.Box.Text;
            quickRow.RecordButton.Content = Loc.T("停止录制");
            SetQuickHotkeyPill(quickRow, Loc.T("正在录制 · 按 Esc 取消"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
        }
        else if (gif)
        {
            _gifHotkeyBeforeRecording = _gifHotkeyBox.Text;
            _gifRecordButton.Content = Loc.T("停止录制");
            SetGifHotkeyPill(Loc.T("正在录制 · 按 Esc 取消"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
        }
        else if (fixedRegion)
        {
            _fixedRegionHotkeyBeforeRecording = _fixedRegionHotkeyBox.Text;
            _fixedRegionRecordButton.Content = Loc.T("停止录制");
            SetFixedRegionHotkeyPill(Loc.T("正在录制 · 按 Esc 取消"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
        }
        else if (fullscreen)
        {
            _fullscreenHotkeyBeforeRecording = _fullscreenHotkeyBox.Text;
            _fullscreenRecordButton.Content = Loc.T("停止录制");
            SetFullscreenHotkeyPill(Loc.T("正在录制 · 按 Esc 取消"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
        }
        else
        {
            _hotkeyBeforeRecording = _hotkeyBox.Text;
            _recordButton.Content = Loc.T("停止录制");
            SetHotkeyPill(Loc.T("正在录制 · 按 Esc 取消"), AppTheme.WarningBrush, AppTheme.WarningSoftBrush);
        }

        ShowError(string.Empty);
        RefreshKeycaps();
        RefreshFullscreenKeycaps();
        RefreshFixedRegionKeycaps();
        RefreshGifKeycaps();
        RefreshQuickKeycaps();
        UpdateHotkeyInputVisibility();
        UpdateFullscreenHotkeyInputVisibility();
        UpdateFixedRegionHotkeyInputVisibility();
        UpdateGifHotkeyInputVisibility();
        foreach (QuickHotkeyRow row in _quickRows)
        {
            UpdateQuickHotkeyInputVisibility(row);
        }

        (quickRow is not null ? quickRow.Box : gif ? _gifHotkeyBox : fixedRegion ? _fixedRegionHotkeyBox : fullscreen ? _fullscreenHotkeyBox : _hotkeyBox).Focus();
    }

    private void StopRecording(bool restoreOriginal)
    {
        if (!_recording)
        {
            return;
        }

        bool wasFixedRegion = _recordingFixedRegion;
        bool wasFullscreen = _recordingFullscreen;
        bool wasGif = _recordingGif;
        QuickHotkeyRow? wasQuick = FindRecordingQuickRow();
        _recording = false;
        _recordingFullscreen = false;
        _recordingFixedRegion = false;
        _recordingGif = false;
        if (wasQuick is not null)
        {
            wasQuick.Recording = false;
            wasQuick.RecordButton.Content = Loc.T("录制");
            if (restoreOriginal)
            {
                wasQuick.Box.Text = wasQuick.BeforeRecording;
            }
        }
        else if (wasGif)
        {
            _gifRecordButton.Content = Loc.T("录制 GIF 录屏热键");
            if (restoreOriginal)
            {
                _gifHotkeyBox.Text = _gifHotkeyBeforeRecording;
            }
        }
        else if (wasFixedRegion)
        {
            _fixedRegionRecordButton.Content = Loc.T("录制固定区域热键");
            if (restoreOriginal)
            {
                _fixedRegionHotkeyBox.Text = _fixedRegionHotkeyBeforeRecording;
            }
        }
        else if (wasFullscreen)
        {
            _fullscreenRecordButton.Content = Loc.T("录制全屏热键");
            if (restoreOriginal)
            {
                _fullscreenHotkeyBox.Text = _fullscreenHotkeyBeforeRecording;
            }
        }
        else
        {
            _recordButton.Content = Loc.T("录制热键");
            if (restoreOriginal)
            {
                _hotkeyBox.Text = _hotkeyBeforeRecording;
            }
        }

        RefreshKeycaps();
        RefreshFullscreenKeycaps();
        RefreshFixedRegionKeycaps();
        RefreshGifKeycaps();
        RefreshQuickKeycaps();
        UpdateHotkeyInputVisibility();
        UpdateFullscreenHotkeyInputVisibility();
        UpdateFixedRegionHotkeyInputVisibility();
        UpdateGifHotkeyInputVisibility();
        foreach (QuickHotkeyRow row in _quickRows)
        {
            UpdateQuickHotkeyInputVisibility(row);
        }

        ValidateAllHotkeys();
    }

    private void UpdateFullscreenHotkeyInputVisibility()
    {
        _fullscreenHotkeyBox.Opacity = (_fullscreenHotkeyBox.IsKeyboardFocused && !_recording) ? 1 : 0;
    }

    private void UpdateFixedRegionHotkeyInputVisibility()
    {
        _fixedRegionHotkeyBox.Opacity = (_fixedRegionHotkeyBox.IsKeyboardFocused && !_recording) ? 1 : 0;
    }

    private void UpdateGifHotkeyInputVisibility()
    {
        _gifHotkeyBox.Opacity = (_gifHotkeyBox.IsKeyboardFocused && !_recording) ? 1 : 0;
    }

    private static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or
        Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or
        Key.LWin or Key.RWin or
        Key.System or Key.None or Key.DeadCharProcessed or Key.ImeProcessed;

    private static HotkeyModifiers ToHotkeyModifiers(ModifierKeys modifiers)
    {
        HotkeyModifiers result = HotkeyModifiers.None;
        if (modifiers.HasFlag(ModifierKeys.Control)) result |= HotkeyModifiers.Control;
        if (modifiers.HasFlag(ModifierKeys.Alt)) result |= HotkeyModifiers.Alt;
        if (modifiers.HasFlag(ModifierKeys.Shift)) result |= HotkeyModifiers.Shift;
        if (modifiers.HasFlag(ModifierKeys.Windows)) result |= HotkeyModifiers.Windows;
        return result;
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_recording)
        {
            return;
        }

        bool fixedRegion = _recordingFixedRegion;
        bool fullscreen = _recordingFullscreen;
        bool gif = _recordingGif;
        QuickHotkeyRow? quickRow = FindRecordingQuickRow();
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            e.Handled = true;
            StopRecording(restoreOriginal: true);
            return;
        }

        if (IsModifierKey(key) || key == Key.ImeProcessed)
        {
            if (key != Key.ImeProcessed)
            {
                e.Handled = true;
            }

            return;
        }

        e.Handled = true;
        ModifierKeys modifierKeys = Keyboard.Modifiers;
        HotkeyModifiers modifiers = ToHotkeyModifiers(modifierKeys);
        int virtualKey = KeyInterop.VirtualKeyFromKey(key);

        if (HotkeyGesture.TryFromVirtualKey(modifiers, virtualKey, out HotkeyGesture gesture, out _))
        {
            _recording = false;
            _recordingFullscreen = false;
            _recordingFixedRegion = false;
            _recordingGif = false;
            if (quickRow is not null)
            {
                quickRow.Recording = false;
                quickRow.RecordButton.Content = Loc.T("录制");
                quickRow.Box.Text = gesture.ToDisplayString();
                AppLog.Info($"{quickRow.LogName} recorded gesture={gesture.ToDisplayString()}");
            }
            else if (gif)
            {
                _gifRecordButton.Content = Loc.T("录制 GIF 录屏热键");
                _gifHotkeyBox.Text = gesture.ToDisplayString();
                AppLog.Info($"gif-hotkey recorded gesture={gesture.ToDisplayString()}");
            }
            else if (fixedRegion)
            {
                _fixedRegionRecordButton.Content = Loc.T("录制固定区域热键");
                _fixedRegionHotkeyBox.Text = gesture.ToDisplayString();
                AppLog.Info($"fixed-region-hotkey recorded gesture={gesture.ToDisplayString()}");
            }
            else if (fullscreen)
            {
                _fullscreenRecordButton.Content = Loc.T("录制全屏热键");
                _fullscreenHotkeyBox.Text = gesture.ToDisplayString();
                AppLog.Info($"fullscreen-hotkey recorded gesture={gesture.ToDisplayString()}");
            }
            else
            {
                _recordButton.Content = Loc.T("录制热键");
                _hotkeyBox.Text = gesture.ToDisplayString();
                AppLog.Info($"hotkey recorded gesture={gesture.ToDisplayString()}");
            }

            UpdateHotkeyInputVisibility();
            UpdateFullscreenHotkeyInputVisibility();
            UpdateFixedRegionHotkeyInputVisibility();
            UpdateGifHotkeyInputVisibility();
            foreach (QuickHotkeyRow row in _quickRows)
            {
                UpdateQuickHotkeyInputVisibility(row);
            }

            RefreshKeycaps();
            RefreshFullscreenKeycaps();
            RefreshFixedRegionKeycaps();
            RefreshGifKeycaps();
            RefreshQuickKeycaps();
            ValidateAllHotkeys();
        }
    }

    // ------------------------------------------------------------------ 界面字体选择

    private void OnFontTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_fontSyncing)
        {
            return;
        }

        UpdateFontPreview();
        // v0.24：输入/切换界面字体立即预览（不写盘）；取消/关闭时由 App 还原已保存字体。
        _previewFont?.Invoke(_fontBox.Text);
        OpenFontPopup(_fontBox.Text);
    }

    private void UpdateFontPreview()
    {
        string raw = _fontBox.Text.Trim();
        string requested = raw.Length == 0 ? AppBrand.DefaultUiFont : raw;
        UiFontResolution resolution = UiFontResolver.Resolve(requested, _installedFonts);
        _fontPreviewText.FontFamily = AppTheme.FontFamilyForSource(resolution.EffectiveSource);
        if (resolution.IsFallback)
        {
            string message = resolution.Notice ?? Loc.F($"本机未安装「{requested}」，当前使用 {resolution.EffectiveDisplayName}");
            _fontHint.Text = message;
            StyleStatusPill(_fontStatusPill, _fontStatusDot, _fontHint, message, AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
        }
        else
        {
            string message = Loc.F($"当前使用：{resolution.EffectiveDisplayName}（{resolution.EffectiveSource}）");
            _fontHint.Text = message;
            StyleStatusPill(_fontStatusPill, _fontStatusDot, _fontHint, message, AppTheme.SuccessBrush, AppTheme.SuccessSoftBrush);
        }

        AutomationProperties.SetName(_fontHint, _fontHint.Text);
    }

    private void OpenFontPopup(string? filter)
    {
        PopulateFontList(filter ?? string.Empty);
        _fontPopup.IsOpen = true;
    }

    private void ToggleFontPopup()
    {
        if (_fontPopup.IsOpen)
        {
            _fontPopup.IsOpen = false;
            _fontBox.Focus();
            return;
        }

        OpenFontPopup(string.Empty);
        SelectCurrentInFontList();
        _fontList.Focus();
        if (_fontList.SelectedItem is ListBoxItem selected)
        {
            selected.Focus();
        }
    }

    private void PopulateFontList(string filter)
    {
        _fontList.Items.Clear();
        string trimmed = filter.Trim();
        foreach (UiFontEntry entry in _installedFonts)
        {
            if (trimmed.Length > 0 && !MatchesFontFilter(entry, trimmed))
            {
                continue;
            }

            var item = new ListBoxItem
            {
                Tag = entry,
                Height = 36,
                Padding = new Thickness(10, 0, 10, 0),
                FontFamily = AppTheme.FontFamilyForSource(entry.Source),
                Foreground = AppTheme.TextBrush,
                FocusVisualStyle = null,
                Template = BuildFontItemTemplate(),
                Content = BuildFontItemContent(entry),
                ToolTip = AppTheme.CreateToolTip(entry.Source == entry.DisplayName ? entry.Source : $"{entry.DisplayName}（{entry.Source}）"),
            };
            item.MouseLeftButtonUp += (_, _) => SelectFontEntry(entry);
            _fontList.Items.Add(item);
        }

        if (_fontList.Items.Count == 0)
        {
            var empty = new TextBlock
            {
                Text = Loc.T("未找到匹配的已安装字体"),
                FontFamily = AppTheme.FontFamily,
                FontSize = 12.5,
                Foreground = AppTheme.MutedBrush,
                Margin = new Thickness(10, 8, 10, 8),
            };
            _fontList.Items.Add(new ListBoxItem { Content = empty, IsHitTestVisible = false, Focusable = false, BorderThickness = new Thickness(0), Padding = new Thickness(0), Template = BuildFontItemTemplate() });
        }
    }

    private void SelectCurrentInFontList()
    {
        string current = _fontBox.Text.Trim();
        UiFontEntry? resolved = _installedFonts.FirstOrDefault(e =>
            string.Equals(e.DisplayName, current, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(e.Source, current, StringComparison.OrdinalIgnoreCase));
        _fontList.SelectedItem = null;
        foreach (object obj in _fontList.Items)
        {
            if (obj is ListBoxItem item && item.Tag is UiFontEntry entry && resolved is not null && ReferenceEquals(entry, resolved))
            {
                _fontList.SelectedItem = item;
                break;
            }
        }
    }

    private static bool MatchesFontFilter(UiFontEntry entry, string filter)
    {
        if (entry.DisplayName.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
            entry.Source.Contains(filter, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (string alias in entry.Aliases)
        {
            if (alias.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static UIElement BuildFontItemContent(UiFontEntry entry)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var name = new TextBlock
        {
            Text = entry.DisplayName,
            FontFamily = AppTheme.FontFamilyForSource(entry.Source),
            FontSize = 13.5,
            Foreground = AppTheme.TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        Grid.SetColumn(name, 0);
        grid.Children.Add(name);
        var sample = new TextBlock
        {
            Text = "Aa 123",
            FontFamily = AppTheme.FontFamilyForSource(entry.Source),
            FontSize = 12,
            Foreground = AppTheme.MutedBrush,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
        };
        Grid.SetColumn(sample, 1);
        grid.Children.Add(sample);
        return grid;
    }

    private void SelectFontEntry(UiFontEntry entry)
    {
        _fontSyncing = true;
        _fontBox.Text = entry.DisplayName;
        _fontBox.CaretIndex = _fontBox.Text.Length;
        _fontSyncing = false;
        _fontPopup.IsOpen = false;
        UpdateFontPreview();
        _previewFont?.Invoke(_fontBox.Text);
        _fontBox.Focus();
    }

    private void ResetFontToDefault()
    {
        _fontSyncing = true;
        _fontBox.Text = AppBrand.DefaultUiFont;
        _fontBox.CaretIndex = _fontBox.Text.Length;
        _fontSyncing = false;
        _fontPopup.IsOpen = false;
        UpdateFontPreview();
        _previewFont?.Invoke(_fontBox.Text);
        _fontBox.Focus();
    }

    private void OnFontBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Down)
        {
            if (!_fontPopup.IsOpen)
            {
                OpenFontPopup(_fontBox.Text);
            }
            else
            {
                SelectCurrentInFontList();
            }

            if (_fontList.Items.Count > 0)
            {
                _fontList.Focus();
                if (_fontList.SelectedItem is null)
                {
                    _fontList.SelectedIndex = 0;
                }

                if (_fontList.SelectedItem is ListBoxItem item)
                {
                    item.Focus();
                }
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _fontPopup.IsOpen)
        {
            _fontPopup.IsOpen = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && _fontPopup.IsOpen)
        {
            UiFontEntry? chosen = null;
            if (_fontList.SelectedItem is ListBoxItem selected && selected.Tag is UiFontEntry selectedEntry)
            {
                chosen = selectedEntry;
            }
            else if (_fontList.Items.Count > 0 && _fontList.Items[0] is ListBoxItem first && first.Tag is UiFontEntry firstEntry)
            {
                chosen = firstEntry;
            }

            if (chosen is not null)
            {
                SelectFontEntry(chosen);
            }
            else
            {
                _fontPopup.IsOpen = false;
            }

            e.Handled = true;
        }
    }

    private void OnFontListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (_fontList.SelectedItem is ListBoxItem item && item.Tag is UiFontEntry entry)
            {
                SelectFontEntry(entry);
            }

            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _fontPopup.IsOpen = false;
            _fontBox.Focus();
            e.Handled = true;
        }
    }

    private static ControlTemplate BuildFontItemTemplate()
    {
        var template = new ControlTemplate(typeof(ListBoxItem));
        var border = new FrameworkElementFactory(typeof(Border)) { Name = "border" };
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border.SetValue(Border.MarginProperty, new Thickness(0, 1, 0, 1));
        border.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(
            ContentPresenter.ContentProperty,
            new Binding(nameof(ContentControl.Content)) { RelativeSource = RelativeSource.TemplatedParent });
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
        border.AppendChild(presenter);
        template.VisualTree = border;

        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("NeutralHover")) { TargetName = "border" });
        template.Triggers.Add(hover);
        var selected = new Trigger { Property = ListBoxItem.IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(Border.BackgroundProperty, AppTheme.ThemeBinding("AccentSoft")) { TargetName = "border" });
        template.Triggers.Add(selected);
        return template;
    }

    // ------------------------------------------------------------------ 保存目录 / 吸附阈值

    private void UpdateSaveDirectoryInfo()
    {
        string entered = _saveDirBox.Text.Trim();
        string resolved = CaptureNaming.ResolveSaveDirectory(entered);
        _saveDirInfo.Text = entered.Length == 0
            ? Loc.F($"当前使用默认目录：{resolved}\n默认目录来自 Windows“图片”已知文件夹下的 Screenshots。")
            : Loc.F($"当前生效目录：{resolved}\n留空或点击“恢复默认”即回到默认目录：{_defaultDirectory}");
        string pillText = entered.Length == 0 ? Loc.T("当前使用默认目录") : Loc.T("当前使用自定义目录");
        Brush fg = entered.Length == 0 ? AppTheme.SuccessBrush : AppTheme.AccentTextBrush;
        Brush bg = entered.Length == 0 ? AppTheme.SuccessSoftBrush : AppTheme.AccentSoftBrush;
        StyleStatusPill(_saveDirStatusPill, _saveDirStatusDot, _saveDirStatusText, pillText, fg, bg);
    }

    private void BrowseSaveDirectory()
    {
        try
        {
            string current = CaptureNaming.ResolveSaveDirectory(_saveDirBox.Text);
            var dialog = new OpenFolderDialog
            {
                Title = Loc.T("选择截图保存目录"),
                Multiselect = false,
            };
            if (Directory.Exists(current))
            {
                dialog.InitialDirectory = current;
            }

            if (dialog.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
            {
                _saveDirBox.Text = dialog.FolderName;
            }
        }
        catch (Exception ex)
        {
            ShowError(Loc.T("无法打开文件夹选择对话框：") + ex.Message);
        }
    }

    private void UpdateThresholdEnabled()
    {
        bool enabled = _snapBox.IsChecked == true;
        if (_thresholdBox is null)
        {
            return;
        }

        _thresholdBox.IsEnabled = enabled;
        _thresholdMinusButton.IsEnabled = enabled && !IsThresholdAtMin();
        _thresholdPlusButton.IsEnabled = enabled && !IsThresholdAtMax();
    }

    private bool IsThresholdAtMin() =>
        int.TryParse(_thresholdBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) &&
        value <= AppSettings.MinSnapThresholdPx;

    private bool IsThresholdAtMax() =>
        int.TryParse(_thresholdBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) &&
        value >= AppSettings.MaxSnapThresholdPx;

    private void AdjustThreshold(int delta)
    {
        if (_snapBox.IsChecked != true)
        {
            return;
        }

        if (!int.TryParse(_thresholdBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            value = AppSettings.DefaultSnapThresholdPx;
        }

        int next = Math.Clamp(value + delta, AppSettings.MinSnapThresholdPx, AppSettings.MaxSnapThresholdPx);
        _thresholdBox.Text = next.ToString(CultureInfo.InvariantCulture);
        UpdateThresholdEnabled();
    }

    // ------------------------------------------------------------------ 截图文件命名格式预览

    private void UpdateFileNameTemplatePreview()
    {
        if (_fileNameTemplateBox is null || _fileNameTemplateHint is null)
        {
            return;
        }

        string raw = _fileNameTemplateBox.Text;
        DateTime now = DateTime.Now;
        int sequence = CaptureNaming.PeekSequence();
        if (!CaptureNaming.TryNormalizeFileNameTemplate(raw, out string normalized, out string? error))
        {
            StyleStatusPill(_fileNameTemplateStatusPill, _fileNameTemplateStatusDot, _fileNameTemplateStatusText, Loc.T("模板无效"), AppTheme.DangerBrush, AppTheme.DangerSoftBrush);
            _fileNameTemplateHint.Text = Loc.F($"模板无效：{error}（保存时会拒绝，可点击“恢复默认”）。");
            _fileNameTemplateHint.Foreground = AppTheme.DangerBrush;
            foreach (TextBlock preview in _fileNamePreviewTexts)
            {
                preview.Text = "—";
                preview.Foreground = AppTheme.MutedBrush;
            }

            return;
        }

        bool isDefault = string.Equals(normalized, AppSettings.DefaultFileNameTemplate, StringComparison.Ordinal);
        StyleStatusPill(
            _fileNameTemplateStatusPill,
            _fileNameTemplateStatusDot,
            _fileNameTemplateStatusText,
            isDefault ? Loc.T("默认模板") : Loc.T("自定义模板"),
            isDefault ? AppTheme.SuccessBrush : AppTheme.AccentTextBrush,
            isDefault ? AppTheme.SuccessSoftBrush : AppTheme.AccentSoftBrush);
        _fileNameTemplateHint.Text = Loc.F($"示例时间：{now:yyyy-MM-dd HH:mm:ss} · 下一个流水号 #{sequence} · 扩展名 {SaveFormats.GetExtension(_saveFormat)} 跟随当前保存格式 {SaveFormats.GetDisplayName(_saveFormat)}（实际取打开另存为对话框/直接保存时的本地时间、真实尺寸与关联窗口）");
        _fileNameTemplateHint.Foreground = AppTheme.MutedBrush;
        CaptureFileType[] types = { CaptureFileType.Screenshot, CaptureFileType.LongScreenshot, CaptureFileType.Pin };
        int[] sampleWidths = { 1920, 1080, 800 };
        int[] sampleHeights = { 1080, 2400, 600 };
        for (int i = 0; i < types.Length; i++)
        {
            string? sampleWindow = types[i] == CaptureFileType.Pin ? null : Loc.T("示例窗口");
            string? sampleApp = types[i] == CaptureFileType.Pin ? null : Loc.T("示例应用");
            _fileNamePreviewTexts[i].Text = CaptureNaming.FormatFileName(now, types[i], normalized, sequence, _saveFormat, sampleWidths[i], sampleHeights[i], sampleWindow, sampleApp);
            _fileNamePreviewTexts[i].Foreground = AppTheme.TextBrush;
            AutomationProperties.SetName(_fileNamePreviewTexts[i], _fileNamePreviewTexts[i].Text);
        }
    }

    // ------------------------------------------------------------------ v0.24 预览重开状态（语言切换 / 草稿保持）

    /// <summary>从当前控件读取未校验草稿（保留原始输入文本与所有选中态），供语言预览重开时保持。</summary>
    private AppSettings BuildDraftSettings()
    {
        int threshold = int.TryParse(_thresholdBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedThreshold)
            ? parsedThreshold
            : AppSettings.DefaultSnapThresholdPx;
        var draft = new AppSettings
        {
            Hotkey = _hotkeyBox.Text,
            SaveDirectory = _saveDirBox.Text,
            Autostart = _autostartBox.IsChecked == true,
            Magnifier = _magnifierBox.IsChecked == true,
            Snap = _snapBox.IsChecked == true,
            SnapThresholdPx = threshold,
            ToolbarLabels = _toolbarLabelsBox.IsChecked == true,
            UiFont = _fontBox.Text,
            FileNameTemplate = _fileNameTemplateBox.Text,
            CaptureDelaySeconds = _delaySeconds,
            FullscreenHotkey = _fullscreenHotkeyBox.Text,
            IncludeCursor = _includeCursorBox.IsChecked == true,
            HidePinsOnCapture = _hidePinsBox.IsChecked == true,
            HistoryEnabled = _historyEnabledBox.IsChecked == true,
            CopyOnSave = _copyOnSaveBox.IsChecked == true,
            AutoSaveOnCopy = _autoSaveOnCopyBox.IsChecked == true,
            MosaicStyle = _mosaicStyle,
            MosaicSize = _mosaicSize,
            TextSize = _textSize,
            TextBackground = _textBackground,
            WatermarkEnabled = _watermarkEnabledBox.IsChecked == true,
            WatermarkText = _watermarkTextBox.Text,
            WatermarkPosition = _watermarkPosition,
            WatermarkOpacity = _watermarkOpacity,
            FixedRegionHotkey = _fixedRegionHotkeyBox.Text,
            FixedRegion = _fixedRegion,
            OcrLanguage = _ocrLanguage,
            RestorePinsOnStartup = _restorePinsOnStartupBox.IsChecked == true,
            SaveFormat = _saveFormat,
            ImageQuality = _imageQuality,
            CaptureSaveHotkey = _quickRows[0].Box.Text,
            CapturePinHotkey = _quickRows[1].Box.Text,
            CaptureOcrHotkey = _quickRows[2].Box.Text,
            CustomCommandEnabled = _customCommandEnabledBox.IsChecked == true,
            CustomCommand = _customCommandBox.Text,
            CustomCommandTrigger = _customCommandTrigger,
            ImageHostEnabled = _imageHostEnabledBox.IsChecked == true,
            ImageHostUrl = _imageHostUrlBox.Text,
            ImageHostHeaders = _imageHostHeadersBox.Text.Replace("\r\n", "\n"),
            ImageHostField = _imageHostFieldBox.Text,
            ImageHostLinkPath = _imageHostLinkPathBox.Text,
            ImageHostTrigger = _imageHostTrigger,
            ThemeMode = _themeMode,
            UiLanguage = _uiLanguage,
            GifHotkey = _gifHotkeyBox.Text,
            GifFps = _gifFps,
            GifMaxSeconds = _gifMaxSeconds,
            GifScalePercent = _gifScalePercent,
            AutoUpdateCheck = _autoUpdateCheckBox.IsChecked == true,
            UpdateFeedUrl = _updateFeedUrlBox.Text,
            UpdateSkippedVersion = _updateSkippedVersion,
            LastUpdateCheck = _updateLastCheck,
            CustomColor = _customColor,
            RecentCustomColors = _recentCustomColors,
        };
        return draft;
    }

    private SettingsWindowRestartState CaptureRestartState()
    {
        double[] vertical = new double[_pageViews.Length];
        double[] horizontal = new double[_pageViews.Length];
        for (int i = 0; i < _pageViews.Length; i++)
        {
            if (_pageViews[i] is ScrollViewer scroll)
            {
                vertical[i] = scroll.VerticalOffset;
                horizontal[i] = scroll.HorizontalOffset;
            }
        }

        return new SettingsWindowRestartState(
            BuildDraftSettings(),
            (int)_currentPage,
            vertical,
            horizontal,
            Left,
            Top,
            _thresholdBox.Text,
            _updateFeedUrlBox.Text,
            _updateStatusMessage,
            _errorText.Visibility == Visibility.Visible ? _errorText.Text : string.Empty);
    }

    // ------------------------------------------------------------------ 保存

    private void OnSave()
    {
        if (_recording)
        {
            StopRecording(restoreOriginal: false);
        }

        ShowError(string.Empty);

        string hotkeyText = _hotkeyBox.Text.Trim();
        if (!HotkeyGesture.TryParse(hotkeyText, out HotkeyGesture gesture, out string hotkeyError))
        {
            string message = Loc.F($"热键无效：{hotkeyError} 未保存任何更改，原热键保持不变。");
            SelectPage(SettingsPage.Hotkey, focusPrimary: false);
            ShowHotkeyBanner(Loc.F($"热键无效：{hotkeyError}"), danger: true);
            ShowError(message);
            _saveButton.IsEnabled = false;
            _hotkeyBox.Focus();
            return;
        }

        if (!_hotkeyAvailable)
        {
            string message = Loc.F($"热键 {gesture.ToDisplayString()} 不可用（被占用），已禁止保存该热键；请更换其他可用热键。原热键保持不变，未保存任何更改。");
            SelectPage(SettingsPage.Hotkey, focusPrimary: false);
            ShowError(message);
            _hotkeyBox.Focus();
            return;
        }

        // v0.14 全屏截图热键：可为空（禁用）；非空时需格式有效、与截图热键不冲突且可用。
        string fullscreenText = _fullscreenHotkeyBox.Text.Trim();
        HotkeyGesture? fullscreenGesture = null;
        if (fullscreenText.Length > 0)
        {
            if (!HotkeyGesture.TryParse(fullscreenText, out HotkeyGesture parsedFullscreen, out string fullscreenError))
            {
                string message = Loc.F($"全屏截图热键无效：{fullscreenError} 未保存任何更改，原热键保持不变。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowFullscreenBanner(Loc.F($"全屏热键无效：{fullscreenError}"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                _fullscreenHotkeyBox.Focus();
                return;
            }

            HotkeyConflict? fsConflict = FindConflictAgainstAll(HotkeySlot.Fullscreen, parsedFullscreen);
            if (fsConflict is not null)
            {
                string message = fsConflict.Message + Loc.T("未保存任何更改；请更换全屏热键或留空禁用。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowFullscreenBanner(fsConflict.Message + Loc.T("请更换或留空禁用。"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                _fullscreenHotkeyBox.Focus();
                return;
            }

            if (!_fullscreenHotkeyAvailable)
            {
                string message = Loc.F($"全屏截图热键 {parsedFullscreen.ToDisplayString()} 不可用（被占用或与其它热键冲突），已禁止保存；请更换可用热键，或点击“清空”后保存。原热键保持不变，未保存任何更改。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowError(message);
                _fullscreenHotkeyBox.Focus();
                return;
            }

            // v0.24：打开设置时已占用且未改动的槽位，保存时自动留空禁用（不注册），由 App 返回禁用提示。
            if (!_fullscreenHotkeyAutoDisable)
            {
                fullscreenGesture = parsedFullscreen;
            }
        }

        // v0.16 固定区域热键：可为空（禁用）；非空时需格式有效、与其它热键不冲突且可用。
        string fixedRegionText = _fixedRegionHotkeyBox.Text.Trim();
        HotkeyGesture? fixedRegionGesture = null;
        if (fixedRegionText.Length > 0)
        {
            if (!HotkeyGesture.TryParse(fixedRegionText, out HotkeyGesture parsedFixedRegion, out string fixedRegionError))
            {
                string message = Loc.F($"固定区域截图热键无效：{fixedRegionError} 未保存任何更改，原热键保持不变。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowFixedRegionBanner(Loc.F($"固定区域热键无效：{fixedRegionError}"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                _fixedRegionHotkeyBox.Focus();
                return;
            }

            HotkeyConflict? fixedConflict = FindConflictAgainstAll(HotkeySlot.FixedRegion, parsedFixedRegion);
            if (fixedConflict is not null)
            {
                string message = fixedConflict.Message + Loc.T("未保存任何更改；请更换固定区域热键或留空禁用。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowFixedRegionBanner(fixedConflict.Message + Loc.T("请更换或留空禁用。"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                _fixedRegionHotkeyBox.Focus();
                return;
            }

            if (!_fixedRegionHotkeyAvailable)
            {
                string message = Loc.F($"固定区域截图热键 {parsedFixedRegion.ToDisplayString()} 不可用（被占用或与其它热键冲突），已禁止保存；请更换可用热键，或点击“清空”后保存。原热键保持不变，未保存任何更改。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowError(message);
                _fixedRegionHotkeyBox.Focus();
                return;
            }

            // v0.24：打开设置时已占用且未改动的槽位，保存时自动留空禁用（不注册），由 App 返回禁用提示。
            if (!_fixedRegionHotkeyAutoDisable)
            {
                fixedRegionGesture = parsedFixedRegion;
            }
        }

        // v0.18 快捷动作热键（可为空禁用；非空时需格式有效、与其它五个热键不冲突且可用）。
        HotkeyGesture?[] quickGestures = new HotkeyGesture?[_quickRows.Length];
        for (int i = 0; i < _quickRows.Length; i++)
        {
            QuickHotkeyRow row = _quickRows[i];
            string quickText = row.Box.Text.Trim();
            if (quickText.Length == 0)
            {
                continue;
            }

            if (!HotkeyGesture.TryParse(quickText, out HotkeyGesture parsedQuick, out string quickError))
            {
                string message = Loc.F($"{row.CommandName}热键无效：{quickError} 未保存任何更改，原热键保持不变。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowQuickBanner(row, Loc.F($"{row.CommandName}热键无效：{quickError}"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                row.Box.Focus();
                return;
            }

            HotkeyConflict? quickConflict = FindConflictAgainstAll(row.Slot, parsedQuick);
            if (quickConflict is not null)
            {
                string message = quickConflict.Message + Loc.T("未保存任何更改；请更换该热键或留空禁用。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowQuickBanner(row, quickConflict.Message + Loc.T("请更换或留空禁用。"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                row.Box.Focus();
                return;
            }

            if (!row.Available)
            {
                string message = Loc.F($"{row.CommandName}热键 {parsedQuick.ToDisplayString()} 不可用（被占用或与其它热键冲突），已禁止保存；请更换可用热键，或点击“清空”后保存。原热键保持不变，未保存任何更改。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowError(message);
                row.Box.Focus();
                return;
            }

            // v0.24：打开设置时已占用且未改动的槽位，保存时自动留空禁用（不注册），由 App 返回禁用提示。
            if (!row.AutoDisable)
            {
                quickGestures[i] = parsedQuick;
            }
        }

        HotkeyGesture? gifGesture = null;
        string gifText = _gifHotkeyBox.Text.Trim();
        if (gifText.Length > 0)
        {
            if (!HotkeyGesture.TryParse(gifText, out HotkeyGesture parsedGif, out string gifError))
            {
                string message = Loc.F($"GIF 录屏热键无效：{gifError} 未保存任何更改，原热键保持不变。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowGifBanner(Loc.F($"GIF 录屏热键无效：{gifError}"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                _gifHotkeyBox.Focus();
                return;
            }

            HotkeyConflict? gifConflict = FindConflictAgainstAll(HotkeySlot.Gif, parsedGif);
            if (gifConflict is not null)
            {
                string message = gifConflict.Message + Loc.T("未保存任何更改；请更换该热键或留空禁用。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowGifBanner(gifConflict.Message + Loc.T("请更换或留空禁用。"), danger: true);
                ShowError(message);
                _saveButton.IsEnabled = false;
                _gifHotkeyBox.Focus();
                return;
            }

            if (!_gifHotkeyAvailable)
            {
                string message = Loc.F($"GIF 录屏热键 {parsedGif.ToDisplayString()} 不可用（被占用或与其它热键冲突），已禁止保存；请更换可用热键，或点击“清空”后保存。原热键保持不变，未保存任何更改。");
                SelectPage(SettingsPage.Hotkey, focusPrimary: false);
                ShowError(message);
                _gifHotkeyBox.Focus();
                return;
            }

            // v0.24：打开设置时已占用且未改动的槽位，保存时自动留空禁用（不注册），由 App 返回禁用提示。
            if (!_gifHotkeyAutoDisable)
            {
                gifGesture = parsedGif;
            }
        }

        if (!SettingsCodec.TryNormalizeWatermarkText(_watermarkTextBox.Text, out string watermarkText))
        {
            string message = Loc.F($"水印文字无效（最多 {AppSettings.MaxWatermarkTextLength} 个字符且不能包含控制字符），未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _watermarkTextBox.Focus();
            return;
        }

        if (!int.TryParse(_thresholdBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int threshold) ||
            threshold < AppSettings.MinSnapThresholdPx || threshold > AppSettings.MaxSnapThresholdPx)
        {
            string message = Loc.F($"吸附阈值需为 {AppSettings.MinSnapThresholdPx}–{AppSettings.MaxSnapThresholdPx} 的整数（物理像素），未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _thresholdBox.Focus();
            return;
        }

        if (!CaptureNaming.TryNormalizeFileNameTemplate(_fileNameTemplateBox.Text, out string fileNameTemplate, out string? templateError))
        {
            string message = Loc.F($"文件名模板无效：{templateError}；未保存任何更改（可点击“恢复默认”）。");
            SelectPage(SettingsPage.Save, focusPrimary: false);
            ShowError(message);
            _fileNameTemplateBox.Focus();
            return;
        }

        // v0.19 自定义命令 / 图床上传校验
        if (!CustomCommandRules.TryNormalizeCommand(_customCommandBox.Text, out string customCommand, out string? customCommandError))
        {
            string message = Loc.F($"自定义命令无效：{customCommandError} 未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _customCommandBox.Focus();
            return;
        }

        if (_customCommandEnabledBox.IsChecked == true && customCommand.Length == 0)
        {
            string message = Loc.T("已启用自定义命令但命令为空，请填写命令或关闭开关。未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _customCommandBox.Focus();
            return;
        }

        if (!ImageHostRules.TryNormalizeUrl(_imageHostUrlBox.Text, out string imageHostUrl, out string? imageHostUrlError))
        {
            string message = Loc.F($"图床上传地址无效：{imageHostUrlError} 未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _imageHostUrlBox.Focus();
            return;
        }

        if (_imageHostEnabledBox.IsChecked == true && imageHostUrl.Length == 0)
        {
            string message = Loc.T("已启用图床上传但上传地址为空，请填写 http/https 地址或关闭开关。未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _imageHostUrlBox.Focus();
            return;
        }

        if (!ImageHostRules.TryNormalizeHeaders(_imageHostHeadersBox.Text, out string imageHostHeaders, out string? imageHostHeadersError))
        {
            string message = Loc.F($"图床请求头无效：{imageHostHeadersError} 未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _imageHostHeadersBox.Focus();
            return;
        }

        if (!ImageHostRules.TryNormalizeFieldName(_imageHostFieldBox.Text, out string imageHostField, out string? imageHostFieldError))
        {
            string message = Loc.F($"图床文件字段名无效：{imageHostFieldError} 未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _imageHostFieldBox.Focus();
            return;
        }

        if (!ImageHostRules.TryNormalizeLinkPath(_imageHostLinkPathBox.Text, out string imageHostLinkPath, out string? imageHostLinkPathError))
        {
            string message = Loc.F($"图床响应链接字段无效：{imageHostLinkPathError} 未保存任何更改。");
            SelectPage(SettingsPage.Switches, focusPrimary: false);
            ShowError(message);
            _imageHostLinkPathBox.Focus();
            return;
        }

        if (!UpdateFeedRules.TryNormalizeFeedUrl(_updateFeedUrlBox.Text, out string normalizedUpdateFeedUrl, out string? updateFeedUrlError))
        {
            string message = Loc.F($"更新源地址无效：{updateFeedUrlError} 未保存任何更改。");
            SelectPage(SettingsPage.About, focusPrimary: false);
            ShowError(message);
            _updateFeedUrlBox.Focus();
            return;
        }

        if (UpdateFeedRules.IsDefaultFeedUrl(normalizedUpdateFeedUrl))
        {
            normalizedUpdateFeedUrl = string.Empty;
        }

        string requestedFontText = _fontBox.Text.Trim();
        string uiFontCandidate = requestedFontText.Length == 0 ? AppBrand.DefaultUiFont : requestedFontText;
        if (!SettingsCodec.TryNormalizeUiFont(uiFontCandidate, out string uiFont))
        {
            string message = Loc.F($"界面字体无效（为空、超过 {AppSettings.MaxUiFontLength} 个字符或包含控制字符），未保存任何更改。");
            SelectPage(SettingsPage.Appearance, focusPrimary: false);
            ShowError(message);
            _fontBox.Focus();
            return;
        }

        string? saveDirectory = string.IsNullOrWhiteSpace(_saveDirBox.Text) ? null : _saveDirBox.Text.Trim();
        bool autostartDesired = _autostartBox.IsChecked == true;

        var requested = new AppSettings
        {
            Hotkey = gesture.ToDisplayString(),
            SaveDirectory = saveDirectory,
            Autostart = autostartDesired,
            Magnifier = _magnifierBox.IsChecked == true,
            Snap = _snapBox.IsChecked == true,
            SnapThresholdPx = threshold,
            ToolbarLabels = _toolbarLabelsBox.IsChecked == true,
            UiFont = uiFont,
            FileNameTemplate = fileNameTemplate,
            CaptureDelaySeconds = _delaySeconds,
            FullscreenHotkey = fullscreenGesture?.ToDisplayString() ?? string.Empty,
            IncludeCursor = _includeCursorBox.IsChecked == true,
            HidePinsOnCapture = _hidePinsBox.IsChecked == true,
            HistoryEnabled = _historyEnabledBox.IsChecked == true,
            CopyOnSave = _copyOnSaveBox.IsChecked == true,
            AutoSaveOnCopy = _autoSaveOnCopyBox.IsChecked == true,
            MosaicStyle = _mosaicStyle,
            MosaicSize = _mosaicSize,
            TextSize = _textSize,
            TextBackground = _textBackground,
            WatermarkEnabled = _watermarkEnabledBox.IsChecked == true,
            WatermarkText = watermarkText,
            WatermarkPosition = _watermarkPosition,
            WatermarkOpacity = _watermarkOpacity,
            FixedRegionHotkey = fixedRegionGesture?.ToDisplayString() ?? string.Empty,
            FixedRegion = _fixedRegion,
            OcrLanguage = _ocrLanguage,
            RestorePinsOnStartup = _restorePinsOnStartupBox.IsChecked == true,
            SaveFormat = _saveFormat,
            ImageQuality = _imageQuality,
            CaptureSaveHotkey = quickGestures[0]?.ToDisplayString() ?? string.Empty,
            CapturePinHotkey = quickGestures[1]?.ToDisplayString() ?? string.Empty,
            CaptureOcrHotkey = quickGestures[2]?.ToDisplayString() ?? string.Empty,
            CustomCommandEnabled = _customCommandEnabledBox.IsChecked == true,
            CustomCommand = customCommand,
            CustomCommandTrigger = _customCommandTrigger,
            ImageHostEnabled = _imageHostEnabledBox.IsChecked == true,
            ImageHostUrl = imageHostUrl,
            ImageHostHeaders = imageHostHeaders,
            ImageHostField = imageHostField,
            ImageHostLinkPath = imageHostLinkPath,
            ImageHostTrigger = _imageHostTrigger,
            ThemeMode = _themeMode,
            UiLanguage = _uiLanguage,
            GifHotkey = gifGesture?.ToDisplayString() ?? string.Empty,
            GifFps = _gifFps,
            GifMaxSeconds = _gifMaxSeconds,
            GifScalePercent = _gifScalePercent,
            AutoUpdateCheck = _autoUpdateCheckBox.IsChecked == true,
            UpdateFeedUrl = normalizedUpdateFeedUrl,
            UpdateSkippedVersion = _updateSkippedVersion,
            LastUpdateCheck = _updateLastCheck,
            CustomColor = _customColor,
            RecentCustomColors = _recentCustomColors,
        };

        SettingsApplyResult result;
        try
        {
            result = _apply(requested, autostartDesired);
        }
        catch (Exception ex)
        {
            result = SettingsApplyResult.Fail(Loc.T("保存设置失败：") + ex.Message);
        }

        if (!result.Success)
        {
            ValidateAllHotkeys();
            ShowError(result.Message);
            return;
        }

        DialogResult = true;
    }
}
