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
    public static CaptureOptions Default { get; } = new(true, true, AppSettings.DefaultSnapThresholdPx, null, true, CaptureNaming.DefaultFileNameTemplate, false, false, MosaicStyle.Pixelate, MosaicModes.MediumBlockPx, TextSize.Medium, TextBackground.None, OcrLanguageMode.Auto, SaveFormat.Png, ImageQuality.Medium);

    public static CaptureOptions FromSettings(AppSettings settings) =>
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
            Enum.IsDefined(settings.ImageQuality) ? settings.ImageQuality : ImageQuality.Medium);
}
