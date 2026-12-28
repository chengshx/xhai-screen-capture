using System.Globalization;
using System.Text;

namespace XhaiScreenCapture.Core.Export;

/// <summary>截图文件类型（用于文件名模板的 {type} 占位符）。</summary>
public enum CaptureFileType
{
    Screenshot,
    LongScreenshot,
    Pin,
}

/// <summary>截图保存的默认命名、文件名模板与目录约定（纯逻辑）。</summary>
public static class CaptureNaming
{
    public const string FilePrefix = "截图_";
    public const string PinFilePrefix = "贴图_";
    public const string LongFilePrefix = "长截图_";
    public const string FileNameTimestampFormat = "yyyyMMdd_HHmmss";

    /// <summary>v0.8 默认文件名模板：{type}_{yyyyMMdd}_{HHmmss}（扩展名 .png 自动添加）。</summary>
    public const string DefaultFileNameTemplate = "{type}_{yyyyMMdd}_{HHmmss}";

    /// <summary>模板长度上限（字符）。</summary>
    public const int MaxFileNameTemplateLength = 120;

    /// <summary>渲染后基础文件名（不含 .png）长度上限，防止超长路径/文件名。</summary>
    public const int MaxRenderedBaseNameLength = 160;

    private static readonly HashSet<string> AllowedPlaceholders = new(StringComparer.Ordinal)
    {
        "type", "yyyy", "MM", "dd", "HH", "mm", "ss", "yyyyMMdd", "HHmmss", "seq",
    };

    private static readonly char[] IllegalFileNameChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

    private static int _sequence;

    /// <summary>当前下一个 {seq} 流水号（不消费；从 1 开始，进程内每次打开另存为对话框时递增）。</summary>
    public static int PeekSequence() => Math.Max(1, Volatile.Read(ref _sequence) + 1);

    /// <summary>取得并消费下一个 {seq} 流水号。</summary>
    public static int NextSequence() => Interlocked.Increment(ref _sequence);

    public static string GetTypeLabel(CaptureFileType type) => type switch
    {
        CaptureFileType.Screenshot => "截图",
        CaptureFileType.LongScreenshot => "长截图",
        CaptureFileType.Pin => "贴图",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "未知截图类型。"),
    };

    /// <summary>默认截图文件名：截图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatPngFileName(DateTime localTime) =>
        $"{FilePrefix}{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>贴图另存为的默认文件名：贴图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatPinPngFileName(DateTime localTime) =>
        $"{PinFilePrefix}{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>长截图另存为的默认文件名：长截图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatLongPngFileName(DateTime localTime) =>
        $"{LongFilePrefix}{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>
    /// 校验并规范化文件名模板：去首尾空白；空/过长/控制字符/Windows 非法字符（\ / : * ? " &lt; &gt; |）/
    /// 仅点号或空格/未闭合或未知占位符/生成文件名为空或以点号空格结尾/超长 → 无效。
    /// </summary>
    public static bool TryNormalizeFileNameTemplate(string? value, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            error = "不能为空";
            return false;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxFileNameTemplateLength)
        {
            error = $"过长（最多 {MaxFileNameTemplateLength} 个字符）";
            return false;
        }

        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (char.IsControl(c))
            {
                error = "包含控制字符";
                return false;
            }

            if (Array.IndexOf(IllegalFileNameChars, c) >= 0)
            {
                error = $"包含非法文件名字符「{c}」";
                return false;
            }

            if (c == '{')
            {
                int close = trimmed.IndexOf('}', i + 1);
                if (close < 0)
                {
                    error = "占位符未闭合（缺少 }）";
                    return false;
                }

                string token = trimmed.Substring(i + 1, close - i - 1);
                if (!AllowedPlaceholders.Contains(token))
                {
                    error = $"未知占位符「{{{token}}}」";
                    return false;
                }

                i = close;
            }
            else if (c == '}')
            {
                error = "存在多余的 }";
                return false;
            }
        }

        bool hasNonDotSpace = false;
        foreach (char c in trimmed)
        {
            if (c != '.' && c != ' ')
            {
                hasNonDotSpace = true;
                break;
            }
        }

        if (!hasNonDotSpace)
        {
            error = "不能仅由点号或空格组成";
            return false;
        }

        // 用示例时间/序号验证三种类型渲染结果（避免生成以点号/空格结尾或超长文件名）。
        var sampleTime = new DateTime(2026, 1, 2, 3, 4, 5);
        foreach (CaptureFileType type in Enum.GetValues<CaptureFileType>())
        {
            string rendered = Expand(trimmed, sampleTime, type, 1);
            string baseName = rendered.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? rendered[..^4] : rendered;
            if (baseName.Length == 0 || baseName.All(c => c == '.' || c == ' '))
            {
                error = "生成的文件名为空或仅由点号/空格组成";
                return false;
            }

            if (baseName.EndsWith('.') || baseName.EndsWith(' '))
            {
                error = "生成的文件名不能以点号或空格结尾";
                return false;
            }

            if (baseName.Length > MaxRenderedBaseNameLength)
            {
                error = $"生成的文件名过长（基础名最多 {MaxRenderedBaseNameLength} 个字符）";
                return false;
            }
        }

        normalized = trimmed;
        return true;
    }

    /// <summary>
    /// 按模板生成带 .png 的文件名（默认名）；模板无效时回退默认模板。localTime 为打开另存为对话框时的本地时间。
    /// 占位符：{type}（截图/长截图/贴图）、{yyyy} {MM} {dd} {HH} {mm} {ss}、{yyyyMMdd}、{HHmmss}、{seq}。
    /// </summary>
    public static string FormatFileName(DateTime localTime, CaptureFileType type, string? template, int sequence)
    {
        string useTemplate = TryNormalizeFileNameTemplate(template, out string normalized, out _)
            ? normalized
            : DefaultFileNameTemplate;
        string rendered = Expand(useTemplate, localTime, type, sequence);
        return EnsurePngExtension(rendered);
    }

    /// <summary>按模板生成文件名并使用下一个 {seq} 流水号（一次调用消费一个序号）。</summary>
    public static string FormatFileNameWithNextSequence(DateTime localTime, CaptureFileType type, string? template) =>
        FormatFileName(localTime, type, template, NextSequence());

    private static string Expand(string template, DateTime localTime, CaptureFileType type, int sequence)
    {
        string typeLabel = GetTypeLabel(type);
        var builder = new StringBuilder(template.Length + 16);
        for (int i = 0; i < template.Length; i++)
        {
            char c = template[i];
            if (c != '{')
            {
                builder.Append(c);
                continue;
            }

            int close = template.IndexOf('}', i + 1);
            string token = template.Substring(i + 1, close - i - 1);
            builder.Append(token switch
            {
                "type" => typeLabel,
                "yyyy" => localTime.Year.ToString("0000", CultureInfo.InvariantCulture),
                "MM" => localTime.Month.ToString("00", CultureInfo.InvariantCulture),
                "dd" => localTime.Day.ToString("00", CultureInfo.InvariantCulture),
                "HH" => localTime.Hour.ToString("00", CultureInfo.InvariantCulture),
                "mm" => localTime.Minute.ToString("00", CultureInfo.InvariantCulture),
                "ss" => localTime.Second.ToString("00", CultureInfo.InvariantCulture),
                "yyyyMMdd" => localTime.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
                "HHmmss" => localTime.ToString("HHmmss", CultureInfo.InvariantCulture),
                "seq" => Math.Max(1, sequence).ToString(CultureInfo.InvariantCulture),
                _ => "{" + token + "}",
            });
            i = close;
        }

        return builder.ToString();
    }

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
