using XhaiScreenCapture.Core.Input;

namespace XhaiScreenCapture.Core.Settings;

/// <summary>
/// 持久化设置模型（对应 %APPDATA%\XhaiScreenCapture\settings.json）。
/// 兼容 v0.1 仅含 hotkey 字段的文件；所有新增字段缺失时使用默认值。
/// </summary>
public sealed record AppSettings
{
    public const string DefaultHotkey = "Alt+A";
    public const int MinSnapThresholdPx = 1;
    public const int MaxSnapThresholdPx = 32;
    public const int DefaultSnapThresholdPx = 8;

    public string Hotkey { get; init; } = HotkeyGesture.Default.ToDisplayString();

    /// <summary>自定义保存目录；null 或空表示使用默认「图片\Screenshots」。</summary>
    public string? SaveDirectory { get; init; }

    public bool Autostart { get; init; }

    public bool Magnifier { get; init; } = true;

    public bool Snap { get; init; } = true;

    public int SnapThresholdPx { get; init; } = DefaultSnapThresholdPx;

    public static AppSettings Default => new();
}
