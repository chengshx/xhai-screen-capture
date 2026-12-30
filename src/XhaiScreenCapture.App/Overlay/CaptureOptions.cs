using XhaiScreenCapture.Core.Annotations;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.Ocr;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>一次截图会话开始时从持久化设置生成的选项快照（v0.14 增加包含鼠标指针/隐藏贴图）。</summary>
internal sealed record CaptureOptions(
    bool MagnifierEnabled,
    bool SnapEnabled,
    int SnapThresholdPx,
    string? SaveDirectory,
    bool ToolbarLabels = true,
    string FileNameTemplate = CaptureNaming.DefaultFileNameTemplate,
    bool IncludeCursor = false,
    bool HidePinsOnCapture = false,
    MosaicStyle MosaicStyle = MosaicStyle.Pixelate,
    int MosaicBlockSize = MosaicModes.MediumBlockPx,
    TextSize TextSize = TextSize.Medium,
    TextBackground TextBackground = TextBackground.None,
    OcrLanguageMode OcrLanguage = OcrLanguageMode.Auto,
    SaveFormat SaveFormat = SaveFormat.Png,
    ImageQuality ImageQuality = ImageQuality.Medium)
{
    /// <summary>v0.24：当前自定义标注颜色（由 settings.json customColor 解析；非法回退 #7C3AED）。</summary>
    public RgbColor CustomColor { get; init; } = CustomColorRules.DefaultCustomColor;

    /// <summary>v0.24：最近使用的自定义颜色（最近在前，最多 5 个）。</summary>
    public IReadOnlyList<RgbColor> RecentCustomColors { get; init; } = Array.Empty<RgbColor>();

    /// <summary>v0.24：用户在截图工具栏选定自定义颜色后的持久化回调（颜色 + 更新后的最近列表）。</summary>
    public Action<RgbColor, IReadOnlyList<RgbColor>>? OnCustomColorChanged { get; init; }

    public static CaptureOptions Default { get; } = new(true, true, AppSettings.DefaultSnapThresholdPx, null, true, CaptureNaming.DefaultFileNameTemplate, false, false, MosaicStyle.Pixelate, MosaicModes.MediumBlockPx, TextSize.Medium, TextBackground.None, OcrLanguageMode.Auto, SaveFormat.Png, ImageQuality.Medium);

    public static CaptureOptions FromSettings(AppSettings settings, Action<RgbColor, IReadOnlyList<RgbColor>>? onCustomColorChanged = null) =>
        new(
            settings.Magnifier,
            settings.Snap,
            settings.SnapThresholdPx,
            settings.SaveDirectory,
            settings.ToolbarLabels,
            settings.FileNameTemplate,
            settings.IncludeCursor,
            settings.HidePinsOnCapture,
            settings.MosaicStyle,
            MosaicModes.ToBlockPx(settings.MosaicSize),
            settings.TextSize,
            settings.TextBackground,
            settings.OcrLanguage,
            Enum.IsDefined(settings.SaveFormat) ? settings.SaveFormat : SaveFormat.Png,
            Enum.IsDefined(settings.ImageQuality) ? settings.ImageQuality : ImageQuality.Medium)
        {
            CustomColor = CustomColorRules.ParseCustomColor(settings.CustomColor),
            RecentCustomColors = CustomColorRules.ParseRecentColors(settings.RecentCustomColors),
            OnCustomColorChanged = onCustomColorChanged,
        };
}
