using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Export;

/// <summary>v0.18 保存图片格式：PNG（默认，无损）/ JPG / WebP。</summary>
public enum SaveFormat
{
    Png = 0,
    Jpg = 1,
    Webp = 2,
}

/// <summary>v0.18 图片质量档位（JPG / WebP 生效；PNG 无损忽略）：低 65 / 中 80 / 高 92。</summary>
public enum ImageQuality
{
    Low = 0,
    Medium = 1,
    High = 2,
}

/// <summary>保存格式与设置字符串（png/jpg/webp）、扩展名、对话框过滤器/默认扩展名的映射（纯逻辑）。</summary>
public static class SaveFormats
{
    public static IReadOnlyList<SaveFormat> All { get; } = Array.AsReadOnly(new[] { SaveFormat.Png, SaveFormat.Jpg, SaveFormat.Webp });

    /// <summary>解析 settings.json 的 saveFormat（仅接受 png / jpg / webp，大小写不敏感）。</summary>
    public static bool TryParse(string? value, out SaveFormat format)
    {
        format = SaveFormat.Png;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "png":
                format = SaveFormat.Png;
                return true;
            case "jpg":
                format = SaveFormat.Jpg;
                return true;
            case "webp":
                format = SaveFormat.Webp;
                return true;
            default:
                return false;
        }
    }

    public static string ToSettingsValue(SaveFormat format) => format switch
    {
        SaveFormat.Png => "png",
        SaveFormat.Jpg => "jpg",
        SaveFormat.Webp => "webp",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "未知保存格式。"),
    };

    public static string GetDisplayName(SaveFormat format) => format switch
    {
        SaveFormat.Png => "PNG",
        SaveFormat.Jpg => "JPG",
        SaveFormat.Webp => "WebP",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "未知保存格式。"),
    };

    public static string GetExtension(SaveFormat format) => format switch
    {
        SaveFormat.Png => ".png",
        SaveFormat.Jpg => ".jpg",
        SaveFormat.Webp => ".webp",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "未知保存格式。"),
    };

    /// <summary>另存为对话框「保存类型」过滤器。</summary>
    public static string GetDialogFilter(SaveFormat format) => format switch
    {
        SaveFormat.Png => Loc.T("PNG 图片 (*.png)|*.png"),
        SaveFormat.Jpg => Loc.T("JPG 图片 (*.jpg)|*.jpg"),
        SaveFormat.Webp => Loc.T("WebP 图片 (*.webp)|*.webp"),
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "未知保存格式。"),
    };
}

/// <summary>图片质量档位（JPG/WebP 的编码质量 65/80/92）与设置字符串映射（纯逻辑）。</summary>
public static class ImageQualities
{
    public const int LowLevel = 65;
    public const int MediumLevel = 80;
    public const int HighLevel = 92;

    public static IReadOnlyList<ImageQuality> All { get; } = Array.AsReadOnly(new[] { ImageQuality.Low, ImageQuality.Medium, ImageQuality.High });

    /// <summary>解析 settings.json 的 imageQuality（仅接受 low / medium / high，大小写不敏感）。</summary>
    public static bool TryParse(string? value, out ImageQuality quality)
    {
        quality = ImageQuality.Medium;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "low":
                quality = ImageQuality.Low;
                return true;
            case "medium":
                quality = ImageQuality.Medium;
                return true;
            case "high":
                quality = ImageQuality.High;
                return true;
            default:
                return false;
        }
    }

    public static string ToSettingsValue(ImageQuality quality) => quality switch
    {
        ImageQuality.Low => "low",
        ImageQuality.Medium => "medium",
        ImageQuality.High => "high",
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, "未知图片质量档位。"),
    };

    public static string GetDisplayName(ImageQuality quality) => quality switch
    {
        ImageQuality.Low => Loc.T("低"),
        ImageQuality.Medium => Loc.T("中"),
        ImageQuality.High => Loc.T("高"),
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, "未知图片质量档位。"),
    };

    /// <summary>编码质量数值（JPG QualityLevel / WebP Quality）：低 65 / 中 80 / 高 92。</summary>
    public static int GetLevel(ImageQuality quality) => quality switch
    {
        ImageQuality.Low => LowLevel,
        ImageQuality.Medium => MediumLevel,
        ImageQuality.High => HighLevel,
        _ => MediumLevel,
    };
}
