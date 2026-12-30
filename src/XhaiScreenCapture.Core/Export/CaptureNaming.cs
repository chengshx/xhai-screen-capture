using System.Globalization;
using XhaiScreenCapture.Core.Ui;
using System.Text;

namespace XhaiScreenCapture.Core.Export;

/// <summary>截图文件类型（用于文件名模板的 {type} 占位符）。</summary>
public enum CaptureFileType
{
    Screenshot,
    LongScreenshot,
    Pin,
    Gif,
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

    /// <summary>渲染后基础文件名（不含扩展名）长度上限，防止超长路径/文件名。</summary>
    public const int MaxRenderedBaseNameLength = 160;

    /// <summary>v0.18：{window}/{app} 占位符替换值的最大长度（超出截断）。</summary>
    public const int MaxPlaceholderValueLength = 64;

    private static readonly HashSet<string> AllowedPlaceholders = new(StringComparer.Ordinal)
    {
        "type", "yyyy", "MM", "dd", "HH", "mm", "ss", "yyyyMMdd", "HHmmss", "seq",
        "w", "h", "window", "app",
    };

    private static readonly string[] KnownImageExtensions = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };

    // 模板校验时用示例值渲染 {w}/{h}/{window}/{app}，确保合法模板能实际生成有效文件名。
    private const int SampleWidth = 1920;
    private const int SampleHeight = 1080;
    private const string SampleWindowTitle = "示例窗口";
    private const string SampleAppName = "示例应用";

    private static readonly char[] IllegalFileNameChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

    private static int _sequence;

    /// <summary>当前下一个 {seq} 流水号（不消费；从 1 开始，进程内每次打开另存为对话框时递增）。</summary>
    public static int PeekSequence() => Math.Max(1, Volatile.Read(ref _sequence) + 1);

    /// <summary>取得并消费下一个 {seq} 流水号。</summary>
    public static int NextSequence() => Interlocked.Increment(ref _sequence);

    public static string GetTypeLabel(CaptureFileType type) => type switch
    {
        CaptureFileType.Screenshot => Loc.P("截图", "Screenshot"),
        CaptureFileType.LongScreenshot => Loc.P("长截图", "Long"),
        CaptureFileType.Pin => Loc.P("贴图", "Pin"),
        CaptureFileType.Gif => Loc.P("动图", "GIF"),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, Loc.P("未知截图类型。", "Unknown capture type.")),
    };

    /// <summary>默认截图文件名：截图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatPngFileName(DateTime localTime) =>
        $"{Loc.P("截图", "Screenshot")}_{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>贴图另存为的默认文件名：贴图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatPinPngFileName(DateTime localTime) =>
        $"{Loc.P("贴图", "Pin")}_{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

    /// <summary>长截图另存为的默认文件名：长截图_yyyyMMdd_HHmmss.png（本地时间）。</summary>
    public static string FormatLongPngFileName(DateTime localTime) =>
        $"{Loc.P("长截图", "Long")}_{localTime.ToString(FileNameTimestampFormat, CultureInfo.InvariantCulture)}.png";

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
            error = Loc.T("不能为空");
            return false;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxFileNameTemplateLength)
        {
            error = Loc.F($"过长（最多 {MaxFileNameTemplateLength} 个字符）");
            return false;
        }

        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (char.IsControl(c))
            {
                error = Loc.T("包含控制字符");
                return false;
            }

            if (Array.IndexOf(IllegalFileNameChars, c) >= 0)
            {
                error = Loc.F($"包含非法文件名字符「{c}」");
                return false;
            }

            if (c == '{')
            {
                int close = trimmed.IndexOf('}', i + 1);
                if (close < 0)
                {
                    error = Loc.T("占位符未闭合（缺少 }）");
                    return false;
                }

                string token = trimmed.Substring(i + 1, close - i - 1);
                if (!AllowedPlaceholders.Contains(token))
                {
                    error = Loc.F($"未知占位符「{{{token}}}」");
                    return false;
                }

                i = close;
            }
            else if (c == '}')
            {
                error = Loc.T("存在多余的 }");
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
            error = Loc.T("不能仅由点号或空格组成");
            return false;
        }

        // 用示例时间/序号/尺寸/窗口/应用验证三种类型渲染结果（避免生成以点号/空格结尾或超长文件名）。
        var sampleTime = new DateTime(2026, 1, 2, 3, 4, 5);
        var sampleContext = new CaptureRenderContext(SaveFormat.Png, SampleWidth, SampleHeight, SampleWindowTitle, SampleAppName);
        foreach (CaptureFileType type in Enum.GetValues<CaptureFileType>())
        {
            string rendered = Expand(trimmed, sampleTime, type, 1, sampleContext);
            string baseName = StripKnownImageExtension(rendered);
            if (baseName.Length == 0 || baseName.All(c => c == '.' || c == ' '))
            {
                error = Loc.T("生成的文件名为空或仅由点号/空格组成");
                return false;
            }

            if (baseName.EndsWith('.') || baseName.EndsWith(' '))
            {
                error = Loc.T("生成的文件名不能以点号或空格结尾");
                return false;
            }

            if (baseName.Length > MaxRenderedBaseNameLength)
            {
                error = Loc.F($"生成的文件名过长（基础名最多 {MaxRenderedBaseNameLength} 个字符）");
                return false;
            }
        }

        normalized = trimmed;
        return true;
    }

    /// <summary>
    /// 按模板生成带 .png 扩展名的文件名（v0.8 兼容默认名）；模板无效时回退默认模板。
    /// localTime 为打开另存为对话框时的本地时间。
    /// </summary>
    public static string FormatFileName(DateTime localTime, CaptureFileType type, string? template, int sequence) =>
        FormatFileName(localTime, type, template, sequence, SaveFormat.Png, 0, 0, null, null);

    /// <summary>v0.18：按模板 + 所选保存格式生成文件名（扩展名随格式为 .png/.jpg/.webp）。
    /// 占位符新增 {w}/{h}（物理像素宽高）、{window}（关联窗口标题）、{app}（关联窗口进程名）；
    /// {window}/{app} 取不到为空串，占位符值清理非法字符/控制字符并截断至 64 字符。</summary>
    public static string FormatFileName(
        DateTime localTime,
        CaptureFileType type,
        string? template,
        int sequence,
        SaveFormat format,
        int width,
        int height,
        string? windowTitle = null,
        string? appName = null)
    {
        string useTemplate = TryNormalizeFileNameTemplate(template, out string normalized, out _)
            ? normalized
            : DefaultFileNameTemplate;
        var context = new CaptureRenderContext(format, width, height, windowTitle, appName);
        string rendered = Expand(useTemplate, localTime, type, sequence, context);
        string baseName = StripKnownImageExtension(rendered.TrimEnd(' ', '.')).TrimEnd(' ', '.');
        if (baseName.Length == 0 || baseName.All(c => c == '.' || c == ' '))
        {
            baseName = GetTypeLabel(type);
        }

        if (baseName.Length > MaxRenderedBaseNameLength)
        {
            baseName = baseName[..MaxRenderedBaseNameLength].TrimEnd(' ', '.');
            if (baseName.Length == 0)
            {
                baseName = GetTypeLabel(type);
            }
        }

        return baseName + SaveFormats.GetExtension(Enum.IsDefined(format) ? format : SaveFormat.Png);
    }

    /// <summary>v0.22：按模板生成 GIF 动图文件名（{type}=动图/GIF；扩展名固定 .gif；重名由调用方解析唯一路径）。</summary>
    public static string FormatGifFileName(
        DateTime localTime,
        string? template,
        int sequence,
        int width,
        int height,
        string? windowTitle = null,
        string? appName = null)
    {
        string useTemplate = TryNormalizeFileNameTemplate(template, out string normalized, out _)
            ? normalized
            : DefaultFileNameTemplate;
        var context = new CaptureRenderContext(SaveFormat.Png, width, height, windowTitle, appName);
        string rendered = Expand(useTemplate, localTime, CaptureFileType.Gif, sequence, context);
        string baseName = StripKnownImageExtension(rendered.TrimEnd(' ', '.')).TrimEnd(' ', '.');
        if (baseName.Length == 0 || baseName.All(c => c == '.' || c == ' '))
        {
            baseName = GetTypeLabel(CaptureFileType.Gif);
        }

        if (baseName.Length > MaxRenderedBaseNameLength)
        {
            baseName = baseName[..MaxRenderedBaseNameLength].TrimEnd(' ', '.');
            if (baseName.Length == 0)
            {
                baseName = GetTypeLabel(CaptureFileType.Gif);
            }
        }

        return baseName + ".gif";
    }

    /// <summary>按模板生成文件名并使用下一个 {seq} 流水号（一次调用消费一个序号；PNG 扩展名，v0.8 兼容）。</summary>
    public static string FormatFileNameWithNextSequence(DateTime localTime, CaptureFileType type, string? template) =>
        FormatFileName(localTime, type, template, NextSequence());

    /// <summary>v0.18：按模板生成所选格式文件名并使用下一个 {seq} 流水号。</summary>
    public static string FormatFileNameWithNextSequence(
        DateTime localTime,
        CaptureFileType type,
        string? template,
        SaveFormat format,
        int width,
        int height,
        string? windowTitle = null,
        string? appName = null) =>
        FormatFileName(localTime, type, template, NextSequence(), format, width, height, windowTitle, appName);

    private static string Expand(string template, DateTime localTime, CaptureFileType type, int sequence, CaptureRenderContext context)
    {
        string typeLabel = GetTypeLabel(type);
        var builder = new StringBuilder(template.Length + 32);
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
                "w" => context.Width > 0 ? context.Width.ToString(CultureInfo.InvariantCulture) : string.Empty,
                "h" => context.Height > 0 ? context.Height.ToString(CultureInfo.InvariantCulture) : string.Empty,
                "window" => SanitizePlaceholderValue(context.WindowTitle),
                "app" => SanitizePlaceholderValue(context.AppName),
                _ => "{" + token + "}",
            });
            i = close;
        }

        return builder.ToString();
    }

    /// <summary>清理占位符值（窗口标题/进程名）：非法文件名字符与控制字符 → '_'，去首尾空白，截断至 64 字符。</summary>
    public static string SanitizePlaceholderValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(Math.Min(value.Length, MaxPlaceholderValueLength));
        foreach (char c in value)
        {
            if (builder.Length >= MaxPlaceholderValueLength)
            {
                break;
            }

            if (char.IsControl(c) || Array.IndexOf(IllegalFileNameChars, c) >= 0)
            {
                builder.Append('_');
            }
            else
            {
                builder.Append(c);
            }
        }

        string sanitized = builder.ToString().Trim();
        if (sanitized.Length > MaxPlaceholderValueLength)
        {
            sanitized = sanitized[..MaxPlaceholderValueLength].Trim();
        }

        return sanitized;
    }

    private static string StripKnownImageExtension(string value)
    {
        foreach (string extension in KnownImageExtensions)
        {
            if (value.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                return value[..^extension.Length];
            }
        }

        return value;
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
    public static string EnsurePngExtension(string path) => EnsureExtension(path, SaveFormat.Png);

    /// <summary>v0.18：确保保存路径带所选格式扩展名（.png/.jpg/.webp），缺少时追加。</summary>
    public static string EnsureExtension(string path, SaveFormat format)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string extension = SaveFormats.GetExtension(Enum.IsDefined(format) ? format : SaveFormat.Png);
        return path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? path : path + extension;
    }
}

/// <summary>v0.18：文件名模板渲染上下文（格式、图像物理像素宽高、关联窗口标题/进程名）。</summary>
public readonly record struct CaptureRenderContext(
    SaveFormat Format = SaveFormat.Png,
    int Width = 0,
    int Height = 0,
    string? WindowTitle = null,
    string? AppName = null);
