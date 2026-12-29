namespace XhaiScreenCapture.Core.Annotations;

/// <summary>v0.15 马赛克样式：像素化（默认）或高斯模糊。</summary>
public enum MosaicStyle
{
    Pixelate,
    GaussianBlur,
}

/// <summary>v0.15 马赛克强度/块大小档位。</summary>
public enum MosaicSize
{
    Small,
    Medium,
    Large,
}

/// <summary>
/// 马赛克样式/大小档位与物理像素块大小映射（纯逻辑，设置与标注共用）。
/// 像素化块大小分别为 6 / 10 / 16 物理像素；高斯模糊使用对应大小的半径（6 / 10 / 16）与高斯核。
/// </summary>
public static class MosaicModes
{
    public const int SmallBlockPx = 6;
    public const int MediumBlockPx = 10;
    public const int LargeBlockPx = 16;

    public static IReadOnlyList<MosaicSize> AllSizes { get; } = Array.AsReadOnly(new[]
    {
        MosaicSize.Small, MosaicSize.Medium, MosaicSize.Large,
    });

    public static IReadOnlyList<MosaicStyle> AllStyles { get; } = Array.AsReadOnly(new[]
    {
        MosaicStyle.Pixelate, MosaicStyle.GaussianBlur,
    });

    public static int ToBlockPx(MosaicSize size) => size switch
    {
        MosaicSize.Small => SmallBlockPx,
        MosaicSize.Medium => MediumBlockPx,
        MosaicSize.Large => LargeBlockPx,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "未知马赛克大小档位。"),
    };

    /// <summary>取最接近的档位（用于旧标注/迁移；6/10/16 之外按距离取最近）。</summary>
    public static MosaicSize ToSize(int blockPx)
    {
        if (blockPx <= 0)
        {
            return MosaicSize.Medium;
        }

        MosaicSize best = MosaicSize.Medium;
        int bestDistance = int.MaxValue;
        foreach (MosaicSize size in AllSizes)
        {
            int distance = Math.Abs(ToBlockPx(size) - blockPx);
            if (distance < bestDistance)
            {
                best = size;
                bestDistance = distance;
            }
        }

        return best;
    }

    public static string ToSettingsValue(MosaicStyle style) => style switch
    {
        MosaicStyle.Pixelate => "pixelate",
        MosaicStyle.GaussianBlur => "blur",
        _ => throw new ArgumentOutOfRangeException(nameof(style), style, "未知马赛克样式。"),
    };

    public static string ToSettingsValue(MosaicSize size) => size switch
    {
        MosaicSize.Small => "small",
        MosaicSize.Medium => "medium",
        MosaicSize.Large => "large",
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "未知马赛克大小。"),
    };

    public static bool TryParseStyle(string? value, out MosaicStyle style)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "pixelate":
            case "pixel":
                style = MosaicStyle.Pixelate;
                return true;
            case "blur":
            case "gaussian":
            case "gaussianblur":
                style = MosaicStyle.GaussianBlur;
                return true;
            default:
                style = MosaicStyle.Pixelate;
                return false;
        }
    }

    public static bool TryParseSize(string? value, out MosaicSize size)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "small":
                size = MosaicSize.Small;
                return true;
            case "medium":
                size = MosaicSize.Medium;
                return true;
            case "large":
                size = MosaicSize.Large;
                return true;
            default:
                size = MosaicSize.Medium;
                return false;
        }
    }
}
