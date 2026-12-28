using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture.App.Overlay;

/// <summary>一次截图会话开始时从持久化设置生成的选项快照。</summary>
internal sealed record CaptureOptions(
    bool MagnifierEnabled,
    bool SnapEnabled,
    int SnapThresholdPx,
    string? SaveDirectory,
    bool ToolbarLabels = false)
{
    public static CaptureOptions Default { get; } = new(true, true, AppSettings.DefaultSnapThresholdPx, null, false);

    public static CaptureOptions FromSettings(AppSettings settings) =>
        new(settings.Magnifier, settings.Snap, settings.SnapThresholdPx, settings.SaveDirectory, settings.ToolbarLabels);
}
