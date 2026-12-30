using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Geometry;
using XhaiScreenCapture.Core.Input;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.Core.Upgrade;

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

            // fixedRegionHotkey（v0.16）：缺失 → 默认 Ctrl+Alt+F；空字符串 → 明确禁用；非法 → 回退默认并警告。
            if (TryGetProperty(root, "fixedRegionHotkey", out JsonElement fixedHotkeyElement))
            {
                if (fixedHotkeyElement.ValueKind == JsonValueKind.String)
                {
                    string rawFixed = (fixedHotkeyElement.GetString() ?? string.Empty).Trim();
                    if (rawFixed.Length == 0)
                    {
                        settings = settings with { FixedRegionHotkey = string.Empty };
                    }
                    else if (HotkeyGesture.TryParse(rawFixed, out HotkeyGesture fixedGesture, out _))
                    {
                        settings = settings with { FixedRegionHotkey = fixedGesture.ToDisplayString() };
                    }
                    else
                    {
                        HotkeyGesture.TryParse(rawFixed, out _, out string fixedError);
                        warnings.Add($"fixedRegionHotkey 配置无效（{fixedError}），已使用默认固定区域热键 {AppSettings.DefaultFixedRegionHotkey}");
                        settings = settings with { FixedRegionHotkey = AppSettings.DefaultFixedRegionHotkey };
                    }
                }
                else
                {
                    warnings.Add($"fixedRegionHotkey 字段类型无效，已使用默认固定区域热键 {AppSettings.DefaultFixedRegionHotkey}");
                    settings = settings with { FixedRegionHotkey = AppSettings.DefaultFixedRegionHotkey };
                }
            }

            // v0.18 三个快捷动作热键：缺失 → 默认；空字符串 → 明确禁用；非法/类型错误 → 回退默认并警告。
            settings = ParseOptionalHotkey(root, "captureSaveHotkey", AppSettings.DefaultCaptureSaveHotkey, "截图并保存", "captureSaveHotkey", warnings, settings);
            settings = ParseOptionalHotkey(root, "capturePinHotkey", AppSettings.DefaultCapturePinHotkey, "截图并贴图", "capturePinHotkey", warnings, settings);
            settings = ParseOptionalHotkey(root, "captureOcrHotkey", AppSettings.DefaultCaptureOcrHotkey, "截图并 OCR", "captureOcrHotkey", warnings, settings);

            // v0.22：GIF 录屏热键（缺失默认 Ctrl+Alt+G；空字符串禁用；非法/类型错误回退默认并警告）
            settings = ParseOptionalHotkey(root, "gifHotkey", AppSettings.DefaultGifHotkey, Loc.T("GIF 录屏"), "gifHotkey", warnings, settings);

            // v0.22：GIF 录制参数（gifFps 5/10/15；gifMaxSeconds 10/30/60；gifScale 100/75/50；缺失默认，非法回退默认并警告）
            settings = ParseGifIntOption(root, "gifFps", AppSettings.DefaultGifFps, AppSettings.IsValidGifFps, "5/10/15", warnings, settings, static (s, v) => s with { GifFps = v });
            settings = ParseGifIntOption(root, "gifMaxSeconds", AppSettings.DefaultGifMaxSeconds, AppSettings.IsValidGifMaxSeconds, "10/30/60", warnings, settings, static (s, v) => s with { GifMaxSeconds = v });
            settings = ParseGifIntOption(root, "gifScale", AppSettings.DefaultGifScalePercent, AppSettings.IsValidGifScalePercent, "100/75/50", warnings, settings, static (s, v) => s with { GifScalePercent = v });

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

            // v0.16：文字标注字号（small / medium 默认 / large）与底色（none 默认 / white / black）
            if (TryGetProperty(root, "textSize", out JsonElement textSizeElement))
            {
                if (textSizeElement.ValueKind == JsonValueKind.String &&
                    TextStyles.TryParseSize(textSizeElement.GetString(), out TextSize parsedTextSize))
                {
                    settings = settings with { TextSize = parsedTextSize };
                }
                else
                {
                    warnings.Add("textSize 无效（仅支持 small / medium / large），已回退默认值 medium");
                    settings = settings with { TextSize = TextSize.Medium };
                }
            }

            if (TryGetProperty(root, "textBackground", out JsonElement textBackgroundElement))
            {
                if (textBackgroundElement.ValueKind == JsonValueKind.String &&
                    TextStyles.TryParseBackground(textBackgroundElement.GetString(), out TextBackground parsedTextBackground))
                {
                    settings = settings with { TextBackground = parsedTextBackground };
                }
                else
                {
                    warnings.Add("textBackground 无效（仅支持 none / white / black），已回退默认值 none");
                    settings = settings with { TextBackground = TextBackground.None };
                }
            }

            // v0.16：文字水印（enabled 默认 false；text 默认「便捷截屏小工具」；position/opacity 非法回退默认并警告）
            settings = ParseBoolean(root, "watermarkEnabled", defaultValue: false, warnings, settings, static (s, v) => s with { WatermarkEnabled = v });
            if (TryGetProperty(root, "watermarkText", out JsonElement watermarkTextElement))
            {
                if (watermarkTextElement.ValueKind == JsonValueKind.String &&
                    TryNormalizeWatermarkText(watermarkTextElement.GetString(), out string normalizedWatermarkText))
                {
                    settings = settings with { WatermarkText = normalizedWatermarkText };
                }
                else
                {
                    warnings.Add($"watermarkText 无效（超过 {AppSettings.MaxWatermarkTextLength} 个字符、包含控制字符或类型错误），已使用默认水印文字「{WatermarkLayout.DefaultText}」");
                    settings = settings with { WatermarkText = WatermarkLayout.DefaultText };
                }
            }

            if (TryGetProperty(root, "watermarkPosition", out JsonElement watermarkPositionElement))
            {
                if (watermarkPositionElement.ValueKind == JsonValueKind.String &&
                    WatermarkLayout.TryParsePosition(watermarkPositionElement.GetString(), out WatermarkPosition parsedWatermarkPosition))
                {
                    settings = settings with { WatermarkPosition = parsedWatermarkPosition };
                }
                else
                {
                    warnings.Add("watermarkPosition 无效（仅支持 bottom-right / bottom-left / top-right / top-left / tile），已回退默认值 bottom-right");
                    settings = settings with { WatermarkPosition = WatermarkPosition.BottomRight };
                }
            }

            if (TryGetProperty(root, "watermarkOpacity", out JsonElement watermarkOpacityElement))
            {
                if (watermarkOpacityElement.ValueKind == JsonValueKind.String &&
                    WatermarkLayout.TryParseOpacity(watermarkOpacityElement.GetString(), out WatermarkOpacity parsedWatermarkOpacity))
                {
                    settings = settings with { WatermarkOpacity = parsedWatermarkOpacity };
                }
                else
                {
                    warnings.Add("watermarkOpacity 无效（仅支持 light / medium / dark），已回退默认值 medium");
                    settings = settings with { WatermarkOpacity = WatermarkOpacity.Medium };
                }
            }

            // v0.16：固定区域（缺失/null → 未设置；对象 x/y/width/height 必须为整数且宽高 > 0，否则回退 null 并警告）
            if (TryGetProperty(root, "fixedRegion", out JsonElement fixedRegionElement))
            {
                if (fixedRegionElement.ValueKind == JsonValueKind.Null)
                {
                    settings = settings with { FixedRegion = null };
                }
                else if (TryParseFixedRegion(fixedRegionElement, out PixelRect? parsedRegion, out string regionError))
                {
                    settings = settings with { FixedRegion = parsedRegion };
                }
                else
                {
                    warnings.Add($"fixedRegion 配置无效（{regionError}），已回退为未设置固定区域");
                    settings = settings with { FixedRegion = null };
                }
            }

            // v0.17：OCR 识别语言（auto 默认 / zh-Hans-CN / en-US；非法回退 auto 并警告）与启动恢复贴图开关（默认 true）
            if (TryGetProperty(root, "ocrLanguage", out JsonElement ocrLanguageElement))
            {
                if (ocrLanguageElement.ValueKind == JsonValueKind.String &&
                    OcrLanguageModes.TryParse(ocrLanguageElement.GetString(), out OcrLanguageMode parsedOcrLanguage))
                {
                    settings = settings with { OcrLanguage = parsedOcrLanguage };
                }
                else
                {
                    warnings.Add("ocrLanguage 无效（仅支持 auto / zh-Hans-CN / en-US），已回退默认值 auto");
                    settings = settings with { OcrLanguage = OcrLanguageMode.Auto };
                }
            }

            settings = ParseBoolean(root, "restorePinsOnStartup", defaultValue: true, warnings, settings, static (s, v) => s with { RestorePinsOnStartup = v });
            // v0.18：保存格式（png 默认 / jpg / webp，非法回退 png 并警告）与图片质量（low / medium 默认 / high，非法回退 medium 并警告）
            if (TryGetProperty(root, "saveFormat", out JsonElement saveFormatElement))
            {
                if (saveFormatElement.ValueKind == JsonValueKind.String &&
                    SaveFormats.TryParse(saveFormatElement.GetString(), out SaveFormat parsedSaveFormat))
                {
                    settings = settings with { SaveFormat = parsedSaveFormat };
                }
                else
                {
                    warnings.Add("saveFormat 无效（仅支持 png / jpg / webp），已回退默认值 png");
                    settings = settings with { SaveFormat = SaveFormat.Png };
                }
            }

            if (TryGetProperty(root, "imageQuality", out JsonElement imageQualityElement))
            {
                if (imageQualityElement.ValueKind == JsonValueKind.String &&
                    ImageQualities.TryParse(imageQualityElement.GetString(), out ImageQuality parsedImageQuality))
                {
                    settings = settings with { ImageQuality = parsedImageQuality };
                }
                else
                {
                    warnings.Add("imageQuality 无效（仅支持 low / medium / high），已回退默认值 medium");
                    settings = settings with { ImageQuality = ImageQuality.Medium };
                }
            }


            // v0.19：自定义动作（自定义命令）与图床上传设置
            settings = ParseBoolean(root, "customCommandEnabled", defaultValue: false, warnings, settings, static (s, v) => s with { CustomCommandEnabled = v });
            if (TryGetProperty(root, "customCommand", out JsonElement customCommandElement))
            {
                if (customCommandElement.ValueKind == JsonValueKind.String &&
                    CustomCommandRules.TryNormalizeCommand(customCommandElement.GetString(), out string normalizedCommand, out string? commandError))
                {
                    settings = settings with { CustomCommand = normalizedCommand };
                }
                else
                {
                    string detail = customCommandElement.ValueKind == JsonValueKind.String
                        ? (CustomCommandRules.TryNormalizeCommand(customCommandElement.GetString(), out _, out string? parseError) ? string.Empty : parseError ?? "无效")
                        : "字段类型无效";
                    warnings.Add($"customCommand 无效（{detail}），已回退为空");
                    settings = settings with { CustomCommand = string.Empty };
                }
            }

            if (TryGetProperty(root, "customCommandTrigger", out JsonElement customTriggerElement))
            {
                if (customTriggerElement.ValueKind == JsonValueKind.String &&
                    ActionTriggers.TryParseCustomTrigger(customTriggerElement.GetString(), out CustomCommandTrigger parsedCustomTrigger))
                {
                    settings = settings with { CustomCommandTrigger = parsedCustomTrigger };
                }
                else
                {
                    warnings.Add("customCommandTrigger 无效（仅支持 save / copy / both），已回退默认值 save");
                    settings = settings with { CustomCommandTrigger = CustomCommandTrigger.AfterSave };
                }
            }

            settings = ParseBoolean(root, "imageHostEnabled", defaultValue: false, warnings, settings, static (s, v) => s with { ImageHostEnabled = v });
            if (TryGetProperty(root, "imageHostUrl", out JsonElement imageHostUrlElement))
            {
                if (imageHostUrlElement.ValueKind == JsonValueKind.String &&
                    ImageHostRules.TryNormalizeUrl(imageHostUrlElement.GetString(), out string normalizedHostUrl, out string? urlError))
                {
                    settings = settings with { ImageHostUrl = normalizedHostUrl };
                }
                else
                {
                    string detail = imageHostUrlElement.ValueKind == JsonValueKind.String
                        ? (ImageHostRules.TryNormalizeUrl(imageHostUrlElement.GetString(), out _, out string? parseError) ? string.Empty : parseError ?? "无效")
                        : "字段类型无效";
                    warnings.Add($"imageHostUrl 无效（{detail}），已回退为空");
                    settings = settings with { ImageHostUrl = string.Empty };
                }
            }

            if (TryGetProperty(root, "imageHostHeaders", out JsonElement imageHostHeadersElement))
            {
                if (imageHostHeadersElement.ValueKind == JsonValueKind.String &&
                    ImageHostRules.TryNormalizeHeaders(imageHostHeadersElement.GetString(), out string normalizedHeaders, out string? headersError))
                {
                    settings = settings with { ImageHostHeaders = normalizedHeaders };
                }
                else
                {
                    string detail = imageHostHeadersElement.ValueKind == JsonValueKind.String
                        ? (ImageHostRules.TryNormalizeHeaders(imageHostHeadersElement.GetString(), out _, out string? parseError) ? string.Empty : parseError ?? "无效")
                        : "字段类型无效";
                    warnings.Add($"imageHostHeaders 无效（{detail}），已回退为空");
                    settings = settings with { ImageHostHeaders = string.Empty };
                }
            }

            if (TryGetProperty(root, "imageHostField", out JsonElement imageHostFieldElement))
            {
                if (imageHostFieldElement.ValueKind == JsonValueKind.String &&
                    ImageHostRules.TryNormalizeFieldName(imageHostFieldElement.GetString(), out string normalizedField, out string? fieldError))
                {
                    settings = settings with { ImageHostField = normalizedField };
                }
                else
                {
                    string detail = imageHostFieldElement.ValueKind == JsonValueKind.String
                        ? (ImageHostRules.TryNormalizeFieldName(imageHostFieldElement.GetString(), out _, out string? parseError) ? string.Empty : parseError ?? "无效")
                        : "字段类型无效";
                    warnings.Add($"imageHostField 无效（{detail}），已回退默认值 {ImageHostRules.DefaultFieldName}");
                    settings = settings with { ImageHostField = ImageHostRules.DefaultFieldName };
                }
            }

            if (TryGetProperty(root, "imageHostLinkPath", out JsonElement imageHostLinkPathElement))
            {
                if (imageHostLinkPathElement.ValueKind == JsonValueKind.String &&
                    ImageHostRules.TryNormalizeLinkPath(imageHostLinkPathElement.GetString(), out string normalizedLinkPath, out string? linkPathError))
                {
                    settings = settings with { ImageHostLinkPath = normalizedLinkPath };
                }
                else
                {
                    string detail = imageHostLinkPathElement.ValueKind == JsonValueKind.String
                        ? (ImageHostRules.TryNormalizeLinkPath(imageHostLinkPathElement.GetString(), out _, out string? parseError) ? string.Empty : parseError ?? "无效")
                        : "字段类型无效";
                    warnings.Add($"imageHostLinkPath 无效（{detail}），已回退为空");
                    settings = settings with { ImageHostLinkPath = string.Empty };
                }
            }

            if (TryGetProperty(root, "imageHostTrigger", out JsonElement imageHostTriggerElement))
            {
                if (imageHostTriggerElement.ValueKind == JsonValueKind.String &&
                    ActionTriggers.TryParseImageHostTrigger(imageHostTriggerElement.GetString(), out ImageHostTrigger parsedImageHostTrigger))
                {
                    settings = settings with { ImageHostTrigger = parsedImageHostTrigger };
                }
                else
                {
                    warnings.Add("imageHostTrigger 无效（仅支持 never / save / copy / both），已回退默认值 never");
                    settings = settings with { ImageHostTrigger = ImageHostTrigger.Never };
                }
            }

            if (settings.CustomCommandEnabled && string.IsNullOrWhiteSpace(settings.CustomCommand))
            {
                warnings.Add("customCommandEnabled 为 true 但 customCommand 为空，已禁用自定义命令");
                settings = settings with { CustomCommandEnabled = false };
            }

            if (settings.ImageHostEnabled && string.IsNullOrWhiteSpace(settings.ImageHostUrl))
            {
                warnings.Add("imageHostEnabled 为 true 但 imageHostUrl 为空或无效，已禁用图床上传");
                settings = settings with { ImageHostEnabled = false };
            }

            // v0.20：主题模式（light 默认 / dark / system；缺失默认、非法/类型错误回退 light 并警告）
            if (TryGetProperty(root, "themeMode", out JsonElement themeModeElement))
            {
                if (themeModeElement.ValueKind == JsonValueKind.String &&
                    ThemeModes.TryParse(themeModeElement.GetString(), out ThemeMode parsedThemeMode))
                {
                    settings = settings with { ThemeMode = parsedThemeMode };
                }
                else
                {
                    warnings.Add("themeMode 无效（仅支持 light / dark / system），已回退默认值 light");
                    settings = settings with { ThemeMode = ThemeMode.Light };
                }
            }

            // v0.21：界面语言（zh-CN 默认 / en-US；缺失默认、非法/类型错误回退 zh-CN 并警告）
            if (TryGetProperty(root, "uiLanguage", out JsonElement uiLanguageElement))
            {
                if (uiLanguageElement.ValueKind == JsonValueKind.String &&
                    UiLanguages.TryParse(uiLanguageElement.GetString(), out UiLanguage parsedUiLanguage))
                {
                    settings = settings with { UiLanguage = parsedUiLanguage };
                }
                else
                {
                    warnings.Add("uiLanguage 无效（仅支持 zh-CN / en-US），已回退默认值 zh-CN");
                    settings = settings with { UiLanguage = UiLanguage.ZhCn };
                }
            }

            // v0.23：在线自动更新设置（autoUpdateCheck 默认 true；updateFeedUrl 空=默认源，非空必须 http/https 绝对地址；
            // updateSkippedVersion 可空版本号；lastUpdateCheck 可空 ISO-8601 UTC 时间；缺失默认、非法回退并警告）
            settings = ParseBoolean(root, "autoUpdateCheck", defaultValue: AppSettings.DefaultAutoUpdateCheck, warnings, settings, static (s, v) => s with { AutoUpdateCheck = v });
            if (TryGetProperty(root, "updateFeedUrl", out JsonElement updateFeedUrlElement))
            {
                if (updateFeedUrlElement.ValueKind == JsonValueKind.String
                    && UpdateFeedRules.TryNormalizeFeedUrl(updateFeedUrlElement.GetString(), out string normalizedUpdateFeedUrl, out _))
                {
                    settings = settings with { UpdateFeedUrl = normalizedUpdateFeedUrl };
                }
                else
                {
                    string detail = updateFeedUrlElement.ValueKind == JsonValueKind.String
                        ? (UpdateFeedRules.TryNormalizeFeedUrl(updateFeedUrlElement.GetString(), out _, out string? parseError) ? string.Empty : parseError ?? "无效")
                        : "字段类型无效";
                    warnings.Add($"updateFeedUrl 无效（{detail}），已回退默认更新源");
                    settings = settings with { UpdateFeedUrl = string.Empty };
                }
            }

            if (TryGetProperty(root, "updateSkippedVersion", out JsonElement updateSkippedElement))
            {
                if (updateSkippedElement.ValueKind == JsonValueKind.String
                    && TryNormalizeUpdateSkippedVersion(updateSkippedElement.GetString(), out string normalizedSkipped))
                {
                    settings = settings with { UpdateSkippedVersion = normalizedSkipped };
                }
                else
                {
                    warnings.Add("updateSkippedVersion 无效（需为版本号字符串），已回退为空");
                    settings = settings with { UpdateSkippedVersion = string.Empty };
                }
            }

            if (TryGetProperty(root, "lastUpdateCheck", out JsonElement lastUpdateCheckElement))
            {
                if (lastUpdateCheckElement.ValueKind == JsonValueKind.String
                    && TryNormalizeLastUpdateCheck(lastUpdateCheckElement.GetString(), out string normalizedLastCheck))
                {
                    settings = settings with { LastUpdateCheck = normalizedLastCheck };
                }
                else
                {
                    warnings.Add("lastUpdateCheck 无效（需为 ISO-8601 时间字符串），已回退为空");
                    settings = settings with { LastUpdateCheck = string.Empty };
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
            // v0.24：自定义标注颜色（#RRGGBB 标准化；非法回退默认）与最近使用颜色列表（逗号分隔 #RRGGBB，最多 5 个；非法回退为空）。
            if (TryGetProperty(root, "customColor", out JsonElement customColorElement))
            {
                if (customColorElement.ValueKind == JsonValueKind.String
                    && CustomColorRules.TryNormalizeCustomColor(customColorElement.GetString(), out string normalizedCustomColor))
                {
                    settings = settings with { CustomColor = normalizedCustomColor };
                }
                else
                {
                    warnings.Add($"customColor 无效（需为 #RRGGBB，如 {CustomColorRules.DefaultCustomColorHex}），已回退默认颜色");
                    settings = settings with { CustomColor = CustomColorRules.DefaultCustomColorHex };
                }
            }

            if (TryGetProperty(root, "recentCustomColors", out JsonElement recentCustomColorsElement))
            {
                if (recentCustomColorsElement.ValueKind == JsonValueKind.String
                    && CustomColorRules.TryNormalizeRecentColors(recentCustomColorsElement.GetString(), out string normalizedRecentColors))
                {
                    settings = settings with { RecentCustomColors = normalizedRecentColors };
                }
                else
                {
                    warnings.Add($"recentCustomColors 无效（需为逗号分隔 #RRGGBB，最多 {CustomColorRules.MaxRecentColors} 个），已回退为空");
                    settings = settings with { RecentCustomColors = string.Empty };
                }
            }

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
        string fixedRegionHotkey = NormalizeFixedRegionHotkey(settings.FixedRegionHotkey);
        TextSize textSize = Enum.IsDefined(settings.TextSize) ? settings.TextSize : TextSize.Medium;
        TextBackground textBackground = Enum.IsDefined(settings.TextBackground) ? settings.TextBackground : TextBackground.None;
        string watermarkText = TryNormalizeWatermarkText(settings.WatermarkText, out string normalizedWatermarkText)
            ? normalizedWatermarkText
            : WatermarkLayout.DefaultText;
        WatermarkPosition watermarkPosition = Enum.IsDefined(settings.WatermarkPosition) ? settings.WatermarkPosition : WatermarkPosition.BottomRight;
        WatermarkOpacity watermarkOpacity = Enum.IsDefined(settings.WatermarkOpacity) ? settings.WatermarkOpacity : WatermarkOpacity.Medium;
        PixelRect? fixedRegion = settings.FixedRegion is PixelRect region && FixedRegionRules.IsValid(region) ? region : null;
        OcrLanguageMode ocrLanguage = Enum.IsDefined(settings.OcrLanguage) ? settings.OcrLanguage : OcrLanguageMode.Auto;
        SaveFormat saveFormat = Enum.IsDefined(settings.SaveFormat) ? settings.SaveFormat : SaveFormat.Png;
        ImageQuality imageQuality = Enum.IsDefined(settings.ImageQuality) ? settings.ImageQuality : ImageQuality.Medium;
        string captureSaveHotkey = NormalizeOptionalHotkey(settings.CaptureSaveHotkey, AppSettings.DefaultCaptureSaveHotkey);
        string capturePinHotkey = NormalizeOptionalHotkey(settings.CapturePinHotkey, AppSettings.DefaultCapturePinHotkey);
        string captureOcrHotkey = NormalizeOptionalHotkey(settings.CaptureOcrHotkey, AppSettings.DefaultCaptureOcrHotkey);
        string customCommand = CustomCommandRules.TryNormalizeCommand(settings.CustomCommand, out string normalizedCustomCommand, out _) ? normalizedCustomCommand : string.Empty;
        bool customCommandEnabled = settings.CustomCommandEnabled && customCommand.Length > 0;
        CustomCommandTrigger customCommandTrigger = Enum.IsDefined(settings.CustomCommandTrigger) ? settings.CustomCommandTrigger : CustomCommandTrigger.AfterSave;
        string imageHostUrl = ImageHostRules.TryNormalizeUrl(settings.ImageHostUrl, out string normalizedImageHostUrl, out _) ? normalizedImageHostUrl : string.Empty;
        bool imageHostEnabled = settings.ImageHostEnabled && imageHostUrl.Length > 0;
        string imageHostHeaders = ImageHostRules.TryNormalizeHeaders(settings.ImageHostHeaders, out string normalizedImageHostHeaders, out _) ? normalizedImageHostHeaders : string.Empty;
        string imageHostField = ImageHostRules.TryNormalizeFieldName(settings.ImageHostField, out string normalizedImageHostField, out _) ? normalizedImageHostField : ImageHostRules.DefaultFieldName;
        string imageHostLinkPath = ImageHostRules.TryNormalizeLinkPath(settings.ImageHostLinkPath, out string normalizedImageHostLinkPath, out _) ? normalizedImageHostLinkPath : string.Empty;
        ImageHostTrigger imageHostTrigger = Enum.IsDefined(settings.ImageHostTrigger) ? settings.ImageHostTrigger : ImageHostTrigger.Never;
        ThemeMode themeMode = Enum.IsDefined(settings.ThemeMode) ? settings.ThemeMode : ThemeMode.Light;
        UiLanguage uiLanguage = Enum.IsDefined(settings.UiLanguage) ? settings.UiLanguage : UiLanguage.ZhCn;
        string gifHotkey = NormalizeOptionalHotkey(settings.GifHotkey, AppSettings.DefaultGifHotkey);
        int gifFps = AppSettings.IsValidGifFps(settings.GifFps) ? settings.GifFps : AppSettings.DefaultGifFps;
        int gifMaxSeconds = AppSettings.IsValidGifMaxSeconds(settings.GifMaxSeconds) ? settings.GifMaxSeconds : AppSettings.DefaultGifMaxSeconds;
        int gifScale = AppSettings.IsValidGifScalePercent(settings.GifScalePercent) ? settings.GifScalePercent : AppSettings.DefaultGifScalePercent;
        string updateFeedUrl = UpdateFeedRules.TryNormalizeFeedUrl(settings.UpdateFeedUrl, out string normalizedUpdateFeedUrl, out _) ? normalizedUpdateFeedUrl : string.Empty;
        string updateSkippedVersion = TryNormalizeUpdateSkippedVersion(settings.UpdateSkippedVersion, out string normalizedUpdateSkippedVersion) ? normalizedUpdateSkippedVersion : string.Empty;
        string lastUpdateCheck = TryNormalizeLastUpdateCheck(settings.LastUpdateCheck, out string normalizedLastUpdateCheck) ? normalizedLastUpdateCheck : string.Empty;
        string customColor = CustomColorRules.TryNormalizeCustomColor(settings.CustomColor, out string normalizedCustomColor)
            ? normalizedCustomColor
            : CustomColorRules.DefaultCustomColorHex;
        string recentCustomColors = CustomColorRules.TryNormalizeRecentColors(settings.RecentCustomColors, out string normalizedRecentCustomColors)
            ? normalizedRecentCustomColors
            : string.Empty;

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
            writer.WriteString("fixedRegionHotkey", fixedRegionHotkey);
            writer.WriteBoolean("includeCursor", settings.IncludeCursor);
            writer.WriteBoolean("hidePinsOnCapture", settings.HidePinsOnCapture);
            writer.WriteBoolean("historyEnabled", settings.HistoryEnabled);
            writer.WriteBoolean("copyOnSave", settings.CopyOnSave);
            writer.WriteBoolean("autoSaveOnCopy", settings.AutoSaveOnCopy);
            writer.WriteString("mosaicStyle", MosaicModes.ToSettingsValue(settings.MosaicStyle));
            writer.WriteString("mosaicSize", MosaicModes.ToSettingsValue(settings.MosaicSize));
            writer.WriteString("textSize", TextStyles.ToSettingsValue(textSize));
            writer.WriteString("textBackground", TextStyles.ToSettingsValue(textBackground));
            writer.WriteBoolean("watermarkEnabled", settings.WatermarkEnabled);
            writer.WriteString("watermarkText", watermarkText);
            writer.WriteString("watermarkPosition", WatermarkLayout.ToSettingsValue(watermarkPosition));
            writer.WriteString("watermarkOpacity", WatermarkLayout.ToSettingsValue(watermarkOpacity));
            writer.WriteString("ocrLanguage", OcrLanguageModes.ToSettingsValue(ocrLanguage));
            writer.WriteBoolean("restorePinsOnStartup", settings.RestorePinsOnStartup);
            writer.WriteString("saveFormat", SaveFormats.ToSettingsValue(saveFormat));
            writer.WriteString("imageQuality", ImageQualities.ToSettingsValue(imageQuality));
            writer.WriteString("captureSaveHotkey", captureSaveHotkey);
            writer.WriteString("capturePinHotkey", capturePinHotkey);
            writer.WriteString("captureOcrHotkey", captureOcrHotkey);
            writer.WriteBoolean("customCommandEnabled", customCommandEnabled);
            writer.WriteString("customCommand", customCommand);
            writer.WriteString("customCommandTrigger", ActionTriggers.ToSettingsValue(customCommandTrigger));
            writer.WriteBoolean("imageHostEnabled", imageHostEnabled);
            writer.WriteString("imageHostUrl", imageHostUrl);
            writer.WriteString("imageHostHeaders", imageHostHeaders);
            writer.WriteString("imageHostField", imageHostField);
            writer.WriteString("imageHostLinkPath", imageHostLinkPath);
            writer.WriteString("imageHostTrigger", ActionTriggers.ToSettingsValue(imageHostTrigger));
            writer.WriteString("themeMode", ThemeModes.ToSettingsValue(themeMode));
            writer.WriteString("uiLanguage", UiLanguages.ToSettingsValue(uiLanguage));
            writer.WriteBoolean("autoUpdateCheck", settings.AutoUpdateCheck);
            writer.WriteString("updateFeedUrl", updateFeedUrl);
            writer.WriteString("updateSkippedVersion", updateSkippedVersion);
            writer.WriteString("lastUpdateCheck", lastUpdateCheck);
            writer.WriteString("customColor", customColor);
            writer.WriteString("recentCustomColors", recentCustomColors);
            writer.WriteString("gifHotkey", gifHotkey);
            writer.WriteNumber("gifFps", gifFps);
            writer.WriteNumber("gifMaxSeconds", gifMaxSeconds);
            writer.WriteNumber("gifScale", gifScale);
            if (fixedRegion is PixelRect fr)
            {
                writer.WriteStartObject("fixedRegion");
                writer.WriteNumber("x", fr.X);
                writer.WriteNumber("y", fr.Y);
                writer.WriteNumber("width", fr.Width);
                writer.WriteNumber("height", fr.Height);
                writer.WriteEndObject();
            }
            else
            {
                writer.WriteNull("fixedRegion");
            }

            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    /// <summary>
    /// 规范化全屏热键字符串：空白 → 空字符串（禁用）；合法 → 标准显示形式；非法 → 默认全屏热键。
    /// </summary>
    private static AppSettings ParseOptionalHotkey(
        JsonElement root,
        string fieldName,
        string defaultHotkey,
        string displayLabel,
        string settingsName,
        List<string> warnings,
        AppSettings settings)
    {
        if (!TryGetProperty(root, fieldName, out JsonElement element))
        {
            return settings;
        }

        string normalized;
        if (element.ValueKind != JsonValueKind.String)
        {
            warnings.Add($"{settingsName} 字段类型无效，已使用默认{displayLabel}热键 {defaultHotkey}");
            normalized = defaultHotkey;
        }
        else
        {
            string raw = (element.GetString() ?? string.Empty).Trim();
            if (raw.Length == 0)
            {
                normalized = string.Empty;
            }
            else if (HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _))
            {
                normalized = parsed.ToDisplayString();
            }
            else
            {
                HotkeyGesture.TryParse(raw, out _, out string error);
                warnings.Add($"{settingsName} 配置无效（{error}），已使用默认{displayLabel}热键 {defaultHotkey}");
                normalized = defaultHotkey;
            }
        }

        return fieldName switch
        {
            "captureSaveHotkey" => settings with { CaptureSaveHotkey = normalized },
            "capturePinHotkey" => settings with { CapturePinHotkey = normalized },
            "captureOcrHotkey" => settings with { CaptureOcrHotkey = normalized },
            _ => settings with { GifHotkey = normalized },
        };
    }

    /// <summary>v0.23：规范化跳过版本字段；空白→空串，非空必须为可解析版本号（保留去空白后的原文本，比较时按版本号等价）。</summary>
    public static bool TryNormalizeUpdateSkippedVersion(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        string trimmed = value.Trim();
        if (!AppVersionComparer.TryParse(trimmed, out _))
        {
            return false;
        }

        normalized = trimmed;
        return true;
    }

    /// <summary>v0.23：规范化上次检查时间字段；空白→空串，非空解析后统一为 UTC yyyy-MM-ddTHH:mm:ssZ。</summary>
    public static bool TryNormalizeLastUpdateCheck(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        string trimmed = value.Trim();
        if (!DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
        {
            return false;
        }

        normalized = parsed.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return true;
    }

    private static AppSettings ParseGifIntOption(
        JsonElement root,
        string name,
        int defaultValue,
        Func<int, bool> isValid,
        string allowedText,
        List<string> warnings,
        AppSettings settings,
        Func<AppSettings, int, AppSettings> apply)
    {
        if (!TryGetProperty(root, name, out JsonElement element))
        {
            return settings;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out int value) && isValid(value))
        {
            return apply(settings, value);
        }

        warnings.Add($"{name} 无效（仅支持 {allowedText}），已回退默认值 {defaultValue}");
        return apply(settings, defaultValue);
    }

    /// <summary>规范化可选热键字符串：空白 → 空字符串（禁用）；合法 → 标准显示形式；非法 → 指定默认值。</summary>
    private static string NormalizeOptionalHotkey(string? value, string defaultHotkey)
    {
        string raw = (value ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            return string.Empty;
        }

        return HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _)
            ? parsed.ToDisplayString()
            : defaultHotkey;
    }

    public static string NormalizeCaptureSaveHotkey(string? value) => NormalizeOptionalHotkey(value, AppSettings.DefaultCaptureSaveHotkey);

    public static string NormalizeCapturePinHotkey(string? value) => NormalizeOptionalHotkey(value, AppSettings.DefaultCapturePinHotkey);

    public static string NormalizeCaptureOcrHotkey(string? value) => NormalizeOptionalHotkey(value, AppSettings.DefaultCaptureOcrHotkey);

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

    /// <summary>规范化固定区域热键字符串：空白 → 空字符串（禁用）；合法 → 标准显示形式；非法 → 默认 Ctrl+Alt+F。</summary>
    public static string NormalizeFixedRegionHotkey(string? value)
    {
        string raw = (value ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            return string.Empty;
        }

        return HotkeyGesture.TryParse(raw, out HotkeyGesture parsed, out _)
            ? parsed.ToDisplayString()
            : AppSettings.DefaultFixedRegionHotkey;
    }

    /// <summary>规范化水印文字：去首尾空白（允许空字符串 = 不叠加）；超过 64 字符或包含控制字符视为无效。</summary>
    public static bool TryNormalizeWatermarkText(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (value is null)
        {
            return true;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > AppSettings.MaxWatermarkTextLength)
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

    private static bool TryParseFixedRegion(JsonElement element, out PixelRect? region, out string error)
    {
        region = null;
        error = string.Empty;
        if (element.ValueKind != JsonValueKind.Object)
        {
            error = "字段类型无效";
            return false;
        }

        if (!TryGetProperty(element, "x", out JsonElement xElement) || xElement.ValueKind != JsonValueKind.Number || !xElement.TryGetInt32(out int x)
            || !TryGetProperty(element, "y", out JsonElement yElement) || yElement.ValueKind != JsonValueKind.Number || !yElement.TryGetInt32(out int y)
            || !TryGetProperty(element, "width", out JsonElement wElement) || wElement.ValueKind != JsonValueKind.Number || !wElement.TryGetInt32(out int width)
            || !TryGetProperty(element, "height", out JsonElement hElement) || hElement.ValueKind != JsonValueKind.Number || !hElement.TryGetInt32(out int height))
        {
            error = "缺少整数 x / y / width / height";
            return false;
        }

        if (width <= 0 || height <= 0)
        {
            error = "宽高必须大于 0";
            return false;
        }

        if (Math.Abs(x) > FixedRegionRules.MaxCoordinateMagnitude || Math.Abs(y) > FixedRegionRules.MaxCoordinateMagnitude
            || width > FixedRegionRules.MaxCoordinateMagnitude || height > FixedRegionRules.MaxCoordinateMagnitude)
        {
            error = "坐标或尺寸超出允许范围";
            return false;
        }

        region = new PixelRect(x, y, width, height);
        return true;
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
