using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Settings;

/// <summary>
/// 持久化设置模型（对应 %APPDATA%\XhaiScreenCapture\settings.json）。
/// 兼容 v0.1 仅含 hotkey 的文件与 v0.2/v0.3 旧配置；所有新增字段缺失时使用默认值。
/// </summary>
public sealed record AppSettings
{
    public const string DefaultHotkey = "Alt+A";

    /// <summary>v0.14 全屏截图全局热键默认值；字段留空（空字符串）表示禁用。</summary>
    public const string DefaultFullscreenHotkey = "Ctrl+Alt+A";

    /// <summary>v0.16 固定区域截图全局热键默认值；字段留空（空字符串）表示禁用。</summary>
    public const string DefaultFixedRegionHotkey = "Ctrl+Alt+F";

    /// <summary>v0.18 快捷动作热键默认值：截图并保存 / 截图并贴图 / 截图并 OCR；字段留空（空字符串）表示禁用。</summary>
    public const string DefaultCaptureSaveHotkey = "Ctrl+Alt+S";
    public const string DefaultCapturePinHotkey = "Ctrl+Alt+P";
    public const string DefaultCaptureOcrHotkey = "Ctrl+Alt+O";

    /// <summary>v0.22 GIF 录屏全局热键默认值；字段留空（空字符串）表示禁用。</summary>
    public const string DefaultGifHotkey = "Ctrl+Alt+G";

    /// <summary>v0.16 水印文字最大长度（字符）。</summary>
    public const int MaxWatermarkTextLength = 64;

    /// <summary>v0.14 延时截图的合法秒数档位（0 = 无延时，默认）。</summary>
    public static readonly IReadOnlyList<int> CaptureDelayOptions = Array.AsReadOnly(new[] { 0, 3, 5, 10 });

    public const int DefaultCaptureDelaySeconds = 0;

    public const int MinSnapThresholdPx = 1;
    public const int MaxSnapThresholdPx = 32;
    public const int DefaultSnapThresholdPx = 8;
    public const string DefaultUiFont = AppBrand.DefaultUiFont;
    public const int MaxUiFontLength = 128;
    public const string DefaultFileNameTemplate = CaptureNaming.DefaultFileNameTemplate;

    /// <summary>v0.22 GIF 录屏参数：帧率 5/10/15（默认 10）、最长时长 10/30/60 秒（默认 30）、输出缩放 100/75/50%（默认 100）。</summary>
    public static IReadOnlyList<int> GifFpsOptions { get; } = Array.AsReadOnly(new[] { 5, 10, 15 });
    public static IReadOnlyList<int> GifMaxSecondsOptions { get; } = Array.AsReadOnly(new[] { 10, 30, 60 });
    public static IReadOnlyList<int> GifScalePercentOptions { get; } = Array.AsReadOnly(new[] { 100, 75, 50 });
    public const int DefaultGifFps = 10;
    public const int DefaultGifMaxSeconds = 30;
    public const int DefaultGifScalePercent = 100;

    /// <summary>v0.23 在线更新默认值。</summary>
    public const bool DefaultAutoUpdateCheck = true;

    /// <summary>设置 schema 版本：v0.8 起为 2（旧文件无此字段，读取时迁移 toolbarLabels 默认值）。</summary>
    public const int CurrentSettingsVersion = 2;

    public string Hotkey { get; init; } = HotkeyGesture.Default.ToDisplayString();

    /// <summary>自定义保存目录；null 或空表示使用默认「图片\Screenshots」。</summary>
    public string? SaveDirectory { get; init; }

    public bool Autostart { get; init; }

    public bool Magnifier { get; init; } = true;

    public bool Snap { get; init; } = true;

    public int SnapThresholdPx { get; init; } = DefaultSnapThresholdPx;

    /// <summary>settings.json schema 版本（v0.8 引入，写出固定为 2）。</summary>
    public int SettingsVersion { get; init; } = CurrentSettingsVersion;

    /// <summary>工具栏是否在图标旁显示文字标签（v0.4 默认关；v0.8 起默认开：图标 + 中文名）。</summary>
    public bool ToolbarLabels { get; init; } = true;

    /// <summary>界面字体（v0.4 引入，v0.7 起默认「等线」；本机未安装时运行时回退安全字体）。</summary>
    public string UiFont { get; init; } = DefaultUiFont;

    /// <summary>截图文件命名格式模板（v0.8 新增；默认 {type}_{yyyyMMdd}_{HHmmss}，扩展名 .png 自动添加）。</summary>
    public string FileNameTemplate { get; init; } = DefaultFileNameTemplate;

    /// <summary>截图前延时秒数（v0.14）：0（无延时，默认）/ 3 / 5 / 10。</summary>
    public int CaptureDelaySeconds { get; init; } = DefaultCaptureDelaySeconds;

    /// <summary>全屏截图热键（v0.14）：默认 Ctrl+Alt+A；空字符串表示禁用（不注册）。</summary>
    public string FullscreenHotkey { get; init; } = DefaultFullscreenHotkey;

    /// <summary>截图冻结帧中是否绘制当前鼠标指针（v0.14，默认关）。</summary>
    public bool IncludeCursor { get; init; }

    /// <summary>截图冻结前及覆盖层会话期间是否临时隐藏所有贴图窗口（v0.14，默认关）。</summary>
    public bool HidePinsOnCapture { get; init; }

    /// <summary>v0.15：是否记录截图历史（默认开；关闭后不再新增，已有历史仍可查看/清理）。</summary>
    public bool HistoryEnabled { get; init; } = true;

    /// <summary>v0.15：Ctrl+S/保存 PNG 成功后同时复制同一合成图到剪贴板（默认关）。</summary>
    public bool CopyOnSave { get; init; }

    /// <summary>v0.15：复制（Enter/完成/双击/全屏热键）成功后自动保存 PNG 到保存目录（默认关）。</summary>
    public bool AutoSaveOnCopy { get; init; }

    /// <summary>v0.15：新绘制马赛克标注的样式（像素化默认 / 高斯模糊）；已有标注保持创建时样式。</summary>
    public MosaicStyle MosaicStyle { get; init; } = XhaiScreenCapture.Core.Annotations.MosaicStyle.Pixelate;

    /// <summary>v0.15：新绘制马赛克标注的强度/块大小（小 6 / 中 10 / 大 16 物理像素）。</summary>
    public MosaicSize MosaicSize { get; init; } = XhaiScreenCapture.Core.Annotations.MosaicSize.Medium;

    /// <summary>v0.16：新建文字标注字号档位（小 18 / 中 24 默认 / 大 32 DIP）；已有标注保持创建时字号。</summary>
    public TextSize TextSize { get; init; } = TextSize.Medium;

    /// <summary>v0.16：新建文字标注底色（无默认 / 白底 / 黑底）；已有标注保持创建时底色。</summary>
    public TextBackground TextBackground { get; init; } = TextBackground.None;

    /// <summary>v0.16：是否在所有输出图像上叠加文字水印（默认关）。</summary>
    public bool WatermarkEnabled { get; init; }

    /// <summary>v0.16：水印文字（默认「便捷截屏小工具」；空文字时不叠加）。</summary>
    public string WatermarkText { get; init; } = WatermarkLayout.DefaultText;

    /// <summary>v0.16：水印位置（右下默认 / 左下 / 右上 / 左上 / 平铺）。</summary>
    public WatermarkPosition WatermarkPosition { get; init; } = WatermarkPosition.BottomRight;

    /// <summary>v0.16：水印透明度（浅 25% / 中 45% 默认 / 深 65%）。</summary>
    public WatermarkOpacity WatermarkOpacity { get; init; } = WatermarkOpacity.Medium;

    /// <summary>v0.16：固定区域截图热键（默认 Ctrl+Alt+F；空字符串表示禁用）。</summary>
    public string FixedRegionHotkey { get; init; } = DefaultFixedRegionHotkey;

    /// <summary>v0.16：固定区域（全局物理像素）；null 表示尚未设置。</summary>
    public PixelRect? FixedRegion { get; init; }

    /// <summary>v0.17：OCR 识别语言（自动/中文优先默认；简体中文 zh-Hans-CN；英文 en-US）。</summary>
    public OcrLanguageMode OcrLanguage { get; init; } = OcrLanguageMode.Auto;

    /// <summary>v0.17：退出时保存仍存在的贴图，启动时恢复上次的贴图（默认开）。</summary>
    public bool RestorePinsOnStartup { get; init; } = true;

    /// <summary>v0.18：保存图片格式（PNG 默认无损 / JPG / WebP）；Ctrl+S、自动保存与快捷动作“截图并保存”生效。</summary>
    public SaveFormat SaveFormat { get; init; } = SaveFormat.Png;

    /// <summary>v0.18：JPG/WebP 图片质量档位（低 65 / 中 80 默认 / 高 92）；PNG 无损忽略。</summary>
    public ImageQuality ImageQuality { get; init; } = ImageQuality.Medium;

    /// <summary>v0.18：截图并保存全局热键（默认 Ctrl+Alt+S；空字符串表示禁用）。</summary>
    public string CaptureSaveHotkey { get; init; } = DefaultCaptureSaveHotkey;

    /// <summary>v0.18：截图并贴图全局热键（默认 Ctrl+Alt+P；空字符串表示禁用）。</summary>
    public string CapturePinHotkey { get; init; } = DefaultCapturePinHotkey;

    /// <summary>v0.18：截图并 OCR 全局热键（默认 Ctrl+Alt+O；空字符串表示禁用）。</summary>
    public string CaptureOcrHotkey { get; init; } = DefaultCaptureOcrHotkey;

    /// <summary>v0.19：是否启用自定义命令（默认关）。</summary>
    public bool CustomCommandEnabled { get; init; }

    /// <summary>v0.19：自定义命令模板（支持 {file}/{type}/{w}/{h}；最长 2000 字符；默认空）。</summary>
    public string CustomCommand { get; init; } = string.Empty;

    /// <summary>v0.19：自定义命令触发时机（保存后默认 / 复制后 / 保存与复制后）。</summary>
    public CustomCommandTrigger CustomCommandTrigger { get; init; } = CustomCommandTrigger.AfterSave;

    /// <summary>v0.19：是否启用图床上传（默认关）。</summary>
    public bool ImageHostEnabled { get; init; }

    /// <summary>v0.19：图床上传地址（仅 http/https；默认空）。</summary>
    public string ImageHostUrl { get; init; } = string.Empty;

    /// <summary>v0.19：图床请求头（多行 Name: Value；默认空）。</summary>
    public string ImageHostHeaders { get; init; } = string.Empty;

    /// <summary>v0.19：图床 multipart 文件字段名（默认 file）。</summary>
    public string ImageHostField { get; init; } = ImageHostRules.DefaultFieldName;

    /// <summary>v0.19：图床响应链接字段 dot 路径（如 data.url；空表示取整个响应文本）。</summary>
    public string ImageHostLinkPath { get; init; } = string.Empty;

    /// <summary>v0.19：图床自动上传时机（不自动默认 / 保存后 / 复制后 / 保存与复制后）。</summary>
    public ImageHostTrigger ImageHostTrigger { get; init; } = ImageHostTrigger.Never;

    /// <summary>v0.20：界面主题（浅色 Light 默认风格 A / 深色 Dark / 跟随系统 System）。</summary>
    public ThemeMode ThemeMode { get; init; } = ThemeMode.Light;

    /// <summary>v0.21：界面语言（zh-CN 默认 / en-US）。</summary>
    public UiLanguage UiLanguage { get; init; } = UiLanguage.ZhCn;

    /// <summary>v0.22：GIF 录屏全局热键（默认 Ctrl+Alt+G；空字符串表示禁用）。</summary>
    public string GifHotkey { get; init; } = DefaultGifHotkey;

    /// <summary>v0.22：GIF 录制帧率（5 / 10 默认 / 15 fps）。</summary>
    public int GifFps { get; init; } = DefaultGifFps;

    /// <summary>v0.22：GIF 最长录制时长（10 / 30 默认 / 60 秒）。</summary>
    public int GifMaxSeconds { get; init; } = DefaultGifMaxSeconds;

    /// <summary>v0.22：GIF 输出缩放百分比（100 默认 / 75 / 50）。</summary>
    public int GifScalePercent { get; init; } = DefaultGifScalePercent;

    /// <summary>v0.23：是否自动检查更新（默认开；启动后约 30 秒查一次，之后每 24 小时查一次；关闭后仍可手动检查）。</summary>
    public bool AutoUpdateCheck { get; init; } = DefaultAutoUpdateCheck;

    /// <summary>v0.23：自定义更新源地址（http/https 绝对地址）；空字符串表示使用内置 GitHub Releases 默认源。</summary>
    public string UpdateFeedUrl { get; init; } = string.Empty;

    /// <summary>v0.23：已跳过的版本（如 0.23.1；空字符串表示未跳过）。</summary>
    public string UpdateSkippedVersion { get; init; } = string.Empty;

    /// <summary>v0.23：上次检查更新时间（ISO-8601 UTC 字符串，如 2026-12-30T10:00:00Z；空字符串表示从未检查）。</summary>
    public string LastUpdateCheck { get; init; } = string.Empty;

    /// <summary>v0.24：自定义标注颜色（标准化 #RRGGBB；缺省 #7C3AED，非法回退默认）。</summary>
    public string CustomColor { get; init; } = CustomColorRules.DefaultCustomColorHex;

    /// <summary>v0.24：最近使用的自定义颜色（逗号分隔 #RRGGBB，最多 5 个、最近在前；缺省为空）。</summary>
    public string RecentCustomColors { get; init; } = string.Empty;

    public static bool IsValidCaptureDelay(int seconds) => seconds is 0 or 3 or 5 or 10;

    public static bool IsValidGifFps(int fps) => fps is 5 or 10 or 15;
    public static bool IsValidGifMaxSeconds(int seconds) => seconds is 10 or 30 or 60;
    public static bool IsValidGifScalePercent(int scalePercent) => scalePercent is 100 or 75 or 50;

    public static AppSettings Default => new();
}
