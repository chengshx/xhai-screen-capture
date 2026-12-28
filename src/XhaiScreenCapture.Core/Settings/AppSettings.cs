using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Input;

namespace XhaiScreenCapture.Core.Settings;

/// <summary>
/// 持久化设置模型（对应 %APPDATA%\XhaiScreenCapture\settings.json）。
/// 兼容 v0.1 仅含 hotkey 的文件与 v0.2/v0.3 旧配置；所有新增字段缺失时使用默认值。
/// </summary>
public sealed record AppSettings
{
    public const string DefaultHotkey = "Alt+A";
    public const int MinSnapThresholdPx = 1;
    public const int MaxSnapThresholdPx = 32;
    public const int DefaultSnapThresholdPx = 8;
    public const string DefaultUiFont = AppBrand.DefaultUiFont;
    public const int MaxUiFontLength = 128;

    public string Hotkey { get; init; } = HotkeyGesture.Default.ToDisplayString();

    /// <summary>自定义保存目录；null 或空表示使用默认「图片\Screenshots」。</summary>
    public string? SaveDirectory { get; init; }

    public bool Autostart { get; init; }

    public bool Magnifier { get; init; } = true;

    public bool Snap { get; init; } = true;

    public int SnapThresholdPx { get; init; } = DefaultSnapThresholdPx;

    /// <summary>工具栏是否在图标旁显示文字标签（v0.4，默认关：纯图标 + 提示）。</summary>
    public bool ToolbarLabels { get; init; }

    /// <summary>界面字体（v0.4 引入，v0.7 起默认「等线」；本机未安装时运行时回退安全字体）。</summary>
    public string UiFont { get; init; } = DefaultUiFont;

    public static AppSettings Default => new();
}
