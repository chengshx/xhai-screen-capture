using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Input;

namespace XhaiScreenCapture.Core.Settings;

/// <summary>settings.json 解析结果：Settings 始终可用；Warnings 记录被忽略/回退的字段。</summary>
public sealed record SettingsParseResult(AppSettings Settings, IReadOnlyList<string> Warnings)
{
    public string? WarningText => Warnings.Count == 0 ? null : string.Join("；", Warnings);
}

/// <summary>SettingsStore.Load 的结果。</summary>
public sealed record SettingsLoadResult(AppSettings Settings, bool FileExisted, bool UsedDefaults, IReadOnlyList<string> Warnings)
{
    public string? WarningText => Warnings.Count == 0 ? null : string.Join("；", Warnings);
}

/// <summary>
/// settings.json 的纯逻辑编解码：
/// - 兼容 v0.1 的 {"hotkey":"Alt+A"}；
/// - 字段缺失用默认值，未知字段忽略，字段名大小写不敏感；
/// - JSON 损坏/根节点不是对象 → 全部回退默认并给出警告；
/// - 单个字段无效 → 仅该字段回退默认并给出警告，其余有效字段保留；
/// - 热键统一规范化（如 "alt+a" → "Alt+A"）。
/// </summary>
public static class SettingsCodec
{
    public const string DefaultHotkey = AppSettings.DefaultHotkey;

    public static SettingsParseResult Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new SettingsParseResult(AppSettings.Default, Array.Empty<string>());
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            return new SettingsParseResult(
                AppSettings.Default,
                new[] { $"settings.json 格式损坏，已回退默认设置（{ex.Message}）" });
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new SettingsParseResult(
                    AppSettings.Default,
                    new[] { "settings.json 根节点不是对象，已回退默认设置" });
            }

            AppSettings settings = AppSettings.Default;
            var warnings = new List<string>();

            // settingsVersion（v0.8）：旧文件（无该字段或版本 < 2）迁移 toolbarLabels 为新默认 true；
            // 其它字段照旧解析，保存时写出新版本 2。
            bool legacySchema = true;
            if (TryGetProperty(root, "settingsVersion", out JsonElement versionElement))
            {
                if (versionElement.ValueKind == JsonValueKind.Number && versionElement.TryGetInt32(out int parsedVersion) && parsedVersion >= 1)
                {
                    legacySchema = parsedVersion < AppSettings.CurrentSettingsVersion;
                }
                else
                {
                    warnings.Add($"settingsVersion 无效，已按旧版设置迁移（toolbarLabels 使用新默认值 true）");
                }
            }

            settings = settings with { SettingsVersion = AppSettings.CurrentSettingsVersion };

            // hotkey
            if (TryGetProperty(root, "hotkey", out JsonElement hotkeyElement))
            {
                if (hotkeyElement.ValueKind == JsonValueKind.String &&
                    HotkeyGesture.TryParse(hotkeyElement.GetString(), out HotkeyGesture gesture, out string error))
                {
                    settings = settings with { Hotkey = gesture.ToDisplayString() };
                }
                else
                {
                    string detail = hotkeyElement.ValueKind == JsonValueKind.String
                        ? (HotkeyGesture.TryParse(hotkeyElement.GetString(), out _, out string parseError) ? string.Empty : parseError)
                        : "hotkey 字段类型无效";
                    warnings.Add($"hotkey 配置无效（{detail}），已使用默认热键 {DefaultHotkey}");
                    settings = settings with { Hotkey = DefaultHotkey };
                }
            }

            // fullscreenHotkey（v0.14）：缺失 → 默认 Ctrl+Alt+A；空字符串 → 明确禁用；非法 → 回退默认并警告。
            if (TryGetProperty(root, "fullscreenHotkey", out JsonElement fullscreenHotkeyElement))
            {
                if (fullscreenHotkeyElement.ValueKind == JsonValueKind.String)
                {
                    string rawFullscreen = (fullscreenHotkeyElement.GetString() ?? string.Empty).Trim();
                    if (rawFullscreen.Length == 0)
                    {
                        settings = settings with { FullscreenHotkey = string.Empty };
                    }
                    else if (HotkeyGesture.TryParse(rawFullscreen, out HotkeyGesture fullscreenGesture, out _))
                    {
                        settings = settings with { FullscreenHotkey = fullscreenGesture.ToDisplayString() };
                    }
                    else
                    {
                        HotkeyGesture.TryParse(rawFullscreen, out _, out string fullscreenError);
                        warnings.Add($"fullscreenHotkey 配置无效（{fullscreenError}），已使用默认全屏热键 {AppSettings.DefaultFullscreenHotkey}");
                        settings = settings with { FullscreenHotkey = AppSettings.DefaultFullscreenHotkey };
                    }
                }
                else
                {
                    warnings.Add($"fullscreenHotkey 字段类型无效，已使用默认全屏热键 {AppSettings.DefaultFullscreenHotkey}");
                    settings = settings with { FullscreenHotkey = AppSettings.DefaultFullscreenHotkey };
                }
            }

            // captureDelaySeconds（v0.14）：仅支持 0/3/5/10 秒；缺失默认 0，非法回退 0 并警告。
            if (TryGetProperty(root, "captureDelaySeconds", out JsonElement delayElement))
            {
                if (delayElement.ValueKind == JsonValueKind.Number &&
                    delayElement.TryGetInt32(out int delaySeconds) &&
                    AppSettings.IsValidCaptureDelay(delaySeconds))
                {
                    settings = settings with { CaptureDelaySeconds = delaySeconds };
                }
                else
                {
                    warnings.Add("captureDelaySeconds 无效（仅支持 0/3/5/10 秒），已回退默认值 0");
                    settings = settings with { CaptureDelaySeconds = AppSettings.DefaultCaptureDelaySeconds };
                }
            }

            // includeCursor / hidePinsOnCapture（v0.14，默认关）
            settings = ParseBoolean(root, "includeCursor", defaultValue: false, warnings, settings, static (s, v) => s with { IncludeCursor = v });
            settings = ParseBoolean(root, "hidePinsOnCapture", defaultValue: false, warnings, settings, static (s, v) => s with { HidePinsOnCapture = v });

            // v0.15：历史/自动动作开关（historyEnabled 默认 true；copyOnSave/autoSaveOnCopy 默认 false）
            settings = ParseBoolean(root, "historyEnabled", defaultValue: true, warnings, settings, static (s, v) => s with { HistoryEnabled = v });
            settings = ParseBoolean(root, "copyOnSave", defaultValue: false, warnings, settings, static (s, v) => s with { CopyOnSave = v });
            settings = ParseBoolean(root, "autoSaveOnCopy", defaultValue: false, warnings, settings, static (s, v) => s with { AutoSaveOnCopy = v });

            // v0.15：马赛克样式（pixelate 默认 / blur）与强度/块大小（small / medium 默认 / large）
            if (TryGetProperty(root, "mosaicStyle", out JsonElement mosaicStyleElement))
            {
                if (mosaicStyleElement.ValueKind == JsonValueKind.String &&
                    MosaicModes.TryParseStyle(mosaicStyleElement.GetString(), out MosaicStyle parsedMosaicStyle))
                {
                    settings = settings with { MosaicStyle = parsedMosaicStyle };
                }
                else
                {
                    warnings.Add("mosaicStyle 无效（仅支持 pixelate / blur），已回退默认值 pixelate");
                    settings = settings with { MosaicStyle = MosaicStyle.Pixelate };
                }
            }

            if (TryGetProperty(root, "mosaicSize", out JsonElement mosaicSizeElement))
            {
                if (mosaicSizeElement.ValueKind == JsonValueKind.String &&
                    MosaicModes.TryParseSize(mosaicSizeElement.GetString(), out MosaicSize parsedMosaicSize))
                {
                    settings = settings with { MosaicSize = parsedMosaicSize };
                }
                else
                {
                    warnings.Add("mosaicSize 无效（仅支持 small / medium / large），已回退默认值 medium");
                    settings = settings with { MosaicSize = MosaicSize.Medium };
                }
            }

            // saveDirectory
            if (TryGetProperty(root, "saveDirectory", out JsonElement directoryElement))
            {
                if (directoryElement.ValueKind == JsonValueKind.Null)
                {
                    settings = settings with { SaveDirectory = null };
                }
                else if (directoryElement.ValueKind == JsonValueKind.String)
                {
                    string trimmed = (directoryElement.GetString() ?? string.Empty).Trim();
                    settings = settings with { SaveDirectory = trimmed.Length == 0 ? null : trimmed };
                }
                else
                {
                    warnings.Add("saveDirectory 字段类型无效，已使用默认保存目录");
                    settings = settings with { SaveDirectory = null };
                }
            }

            // autostart / magnifier / snap
            settings = ParseBoolean(root, "autostart", defaultValue: false, warnings, settings, static (s, v) => s with { Autostart = v });
            settings = ParseBoolean(root, "magnifier", defaultValue: true, warnings, settings, static (s, v) => s with { Magnifier = v });
            settings = ParseBoolean(root, "snap", defaultValue: true, warnings, settings, static (s, v) => s with { Snap = v });

            // toolbarLabels（v0.4 引入；v0.8 默认 true；旧 schema 无版本字段时迁移为新默认 true */
            if (legacySchema)
            {
                settings = settings with { ToolbarLabels = true };
            }
            else
            {
                settings = ParseBoolean(root, "toolbarLabels", defaultValue: true, warnings, settings, static (s, v) => s with { ToolbarLabels = v });
            }

            // uiFont（v0.4）
            if (TryGetProperty(root, "uiFont", out JsonElement uiFontElement))
            {
                if (uiFontElement.ValueKind == JsonValueKind.String &&
                    TryNormalizeUiFont(uiFontElement.GetString(), out string normalizedFont))
                {
                    settings = settings with { UiFont = normalizedFont };
                }
                else
                {
                    warnings.Add($"uiFont 无效（为空、过长或包含控制字符），已使用默认界面字体 {AppSettings.DefaultUiFont}");
                    settings = settings with { UiFont = AppSettings.DefaultUiFont };
                }
            }

            // fileNameTemplate（v0.8）
            if (TryGetProperty(root, "fileNameTemplate", out JsonElement fileNameTemplateElement))
            {
                if (fileNameTemplateElement.ValueKind == JsonValueKind.String &&
                    CaptureNaming.TryNormalizeFileNameTemplate(fileNameTemplateElement.GetString(), out string normalizedTemplate, out string? templateError))
                {
                    settings = settings with { FileNameTemplate = normalizedTemplate };
                }
                else
                {
                    string detail = fileNameTemplateElement.ValueKind == JsonValueKind.String
                        ? (CaptureNaming.TryNormalizeFileNameTemplate(fileNameTemplateElement.GetString(), out _, out string? parseError) ? string.Empty : parseError ?? "无效")
                        : "字段类型无效";
                    warnings.Add($"fileNameTemplate 无效（{detail}），已使用默认模板 {AppSettings.DefaultFileNameTemplate}");
                    settings = settings with { FileNameTemplate = AppSettings.DefaultFileNameTemplate };
                }
            }

            // snapThresholdPx
            if (TryGetProperty(root, "snapThresholdPx", out JsonElement thresholdElement))
            {
                bool valid = false;
                int threshold = AppSettings.DefaultSnapThresholdPx;
                if (thresholdElement.ValueKind == JsonValueKind.Number && thresholdElement.TryGetInt32(out int parsed))
                {
                    if (parsed >= AppSettings.MinSnapThresholdPx && parsed <= AppSettings.MaxSnapThresholdPx)
                    {
                        valid = true;
                        threshold = parsed;
                    }
                }

                if (valid)
                {
                    settings = settings with { SnapThresholdPx = threshold };
                }
                else
                {
                    warnings.Add($"snapThresholdPx 无效或超出范围（{AppSettings.MinSnapThresholdPx}–{AppSettings.MaxSnapThresholdPx}），已使用默认值 {AppSettings.DefaultSnapThresholdPx}");
                    settings = settings with { SnapThresholdPx = AppSettings.DefaultSnapThresholdPx };
                }
            }

            return new SettingsParseResult(settings, warnings);
        }
    }

    public static string Serialize(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string hotkey = HotkeyGesture.TryParse(settings.Hotkey, out HotkeyGesture parsed, out _)
            ? parsed.ToDisplayString()
            : DefaultHotkey;
        string? directory = string.IsNullOrWhiteSpace(settings.SaveDirectory) ? null : settings.SaveDirectory.Trim();
        int threshold = Math.Clamp(settings.SnapThresholdPx, AppSettings.MinSnapThresholdPx, AppSettings.MaxSnapThresholdPx);
        string uiFont = TryNormalizeUiFont(settings.UiFont, out string normalizedFont) ? normalizedFont : AppSettings.DefaultUiFont;
        string fileNameTemplate = CaptureNaming.TryNormalizeFileNameTemplate(settings.FileNameTemplate, out string normalizedTemplate, out _)
            ? normalizedTemplate
            : AppSettings.DefaultFileNameTemplate;
        int captureDelay = AppSettings.IsValidCaptureDelay(settings.CaptureDelaySeconds)
            ? settings.CaptureDelaySeconds
            : AppSettings.DefaultCaptureDelaySeconds;
        string fullscreenHotkey = NormalizeFullscreenHotkey(settings.FullscreenHotkey);

        var options = new JsonWriterOptions
        {
            Indented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, options))
        {
            writer.WriteStartObject();
            writer.WriteNumber("settingsVersion", AppSettings.CurrentSettingsVersion);
            writer.WriteString("hotkey", hotkey);
            if (directory is null)
            {
                writer.WriteNull("saveDirectory");
            }
            else
            {
                writer.WriteString("saveDirectory", directory);
            }

            writer.WriteBoolean("autostart", settings.Autostart);
            writer.WriteBoolean("magnifier", settings.Magnifier);
            writer.WriteBoolean("snap", settings.Snap);
            writer.WriteNumber("snapThresholdPx", threshold);
            writer.WriteBoolean("toolbarLabels", settings.ToolbarLabels);
            writer.WriteString("uiFont", uiFont);
            writer.WriteString("fileNameTemplate", fileNameTemplate);
            writer.WriteNumber("captureDelaySeconds", captureDelay);
            writer.WriteString("fullscreenHotkey", fullscreenHotkey);
            writer.WriteBoolean("includeCursor", settings.IncludeCursor);
            writer.WriteBoolean("hidePinsOnCapture", settings.HidePinsOnCapture);
            writer.WriteBoolean("historyEnabled", settings.HistoryEnabled);
            writer.WriteBoolean("copyOnSave", settings.CopyOnSave);
            writer.WriteBoolean("autoSaveOnCopy", settings.AutoSaveOnCopy);
            writer.WriteString("mosaicStyle", MosaicModes.ToSettingsValue(settings.MosaicStyle));
            writer.WriteString("mosaicSize", MosaicModes.ToSettingsValue(settings.MosaicSize));
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    /// <summary>
    /// 规范化全屏热键字符串：空白 → 空字符串（禁用）；合法 → 标准显示形式；非法 → 默认全屏热键。
    /// </summary>
    public static string NormalizeFullscreenHotkey(string? value)
    {
        string raw = (value ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            return string.Empty;
        }

        return HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _)
            ? parsed.ToDisplayString()
            : AppSettings.DefaultFullscreenHotkey;
    }

    private static AppSettings ParseBoolean(
        JsonElement root,
        string name,
        bool defaultValue,
        List<string> warnings,
        AppSettings settings,
        Func<AppSettings, bool, AppSettings> apply)
    {
        if (!TryGetProperty(root, name, out JsonElement element))
        {
            return settings;
        }

        if (element.ValueKind == JsonValueKind.True)
        {
            return apply(settings, true);
        }

        if (element.ValueKind == JsonValueKind.False)
        {
            return apply(settings, false);
        }

        warnings.Add($"{name} 字段类型无效，已使用默认值 {(defaultValue ? "true" : "false")}");
        return apply(settings, defaultValue);
    }

    /// <summary>规范化界面字体值：去首尾空白；为空、超过长度上限或含控制字符时视为无效。</summary>
    public static bool TryNormalizeUiFont(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > AppSettings.MaxUiFontLength)
        {
            return false;
        }

        foreach (char c in trimmed)
        {
            if (char.IsControl(c))
            {
                return false;
            }
        }

        normalized = trimmed;
        return true;
    }

    private static bool TryGetProperty(JsonElement root, string name, out JsonElement value)
    {
        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}

/// <summary>
/// 设置文件读写：读取失败/缺失/损坏时回退默认（由 SettingsCodec 给出警告），保存采用同目录临时文件 + 覆盖移动。
/// </summary>
public sealed class SettingsStore
{
    public SettingsStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }

    public SettingsLoadResult Load()
    {
        if (!File.Exists(FilePath))
        {
            return new SettingsLoadResult(AppSettings.Default, FileExisted: false, UsedDefaults: true, Array.Empty<string>());
        }

        string text;
        try
        {
            text = File.ReadAllText(FilePath, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            return new SettingsLoadResult(
                AppSettings.Default,
                FileExisted: true,
                UsedDefaults: true,
                new[] { $"无法读取 settings.json，已回退默认设置（{ex.Message}）" });
        }

        SettingsParseResult parsed = SettingsCodec.Parse(text);
        return new SettingsLoadResult(parsed.Settings, FileExisted: true, UsedDefaults: parsed.Warnings.Count > 0, parsed.Warnings);
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string json = SettingsCodec.Serialize(settings);
        string? directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = FilePath + ".tmp";
        File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(tempPath, FilePath, overwrite: true);
    }
}
