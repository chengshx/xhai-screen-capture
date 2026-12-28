using System.Globalization;

namespace XhaiScreenCapture.Core.Export;

/// <summary>截图保存的默认命名与目录约定。</summary>
public static class CaptureNaming
{
    public const string FilePrefix = "截图_";
    public const string PinFilePrefix = "贴图_";
    public const string LongFilePrefix = "长截图_";
    public const string FileNameTimestampFormat = "yyyyMMdd_HHmmss";

    /// <summary>默认文件名：截图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatPngFileName(DateTime localTime) =>
        $"{FilePrefix}{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>贴图另存为的默认文件名：贴图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatPinPngFileName(DateTime localTime) =>
        $"{PinFilePrefix}{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>长截图另存为的默认文件名：长截图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatLongPngFileName(DateTime localTime) =>
        $"{LongFilePrefix}{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>默认目录：当前用户“图片”文件夹下的 Screenshots。</summary>
    public static string GetDefaultDirectory()
    {
        string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        if (string.IsNullOrWhiteSpace(pictures))
        {
            pictures = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Pictures");
        }

        return Path.Combine(pictures, "Screenshots");
    }

    /// <summary>解析设置中的保存目录：自定义目录非空时优先，否则使用默认「图片\Screenshots」。</summary>
    public static string ResolveSaveDirectory(string? customDirectory)
    {
        if (!string.IsNullOrWhiteSpace(customDirectory))
        {
            return customDirectory.Trim();
        }

        return GetDefaultDirectory();
    }

    /// <summary>确保保存路径带 .png 扩展名。</summary>
    public static string EnsurePngExtension(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? path : path + ".png";
    }
}
