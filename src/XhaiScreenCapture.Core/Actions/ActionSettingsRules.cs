using System.Text;
using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Actions;

/// <summary>v0.19 自定义命令模板校验/规范化（纯逻辑）。</summary>
public static class CustomCommandRules
{
    public const int MaxCommandLength = 2000;

    /// <summary>规范化命令模板：去首尾空白；空/纯空白允许（返回空串）；拒绝控制字符与超长。</summary>
    public static bool TryNormalizeCommand(string? value, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxCommandLength)
        {
            error = Loc.F($"过长（最多 {MaxCommandLength} 个字符）");
            return false;
        }

        for (int i = 0; i < trimmed.Length; i++)
        {
            if (char.IsControl(trimmed[i]))
            {
                error = Loc.T("包含控制字符");
                return false;
            }
        }

        normalized = trimmed;
        return true;
    }
}

/// <summary>一条图床请求头。</summary>
public sealed record ImageHostHeader(string Name, string Value);

/// <summary>v0.19 图床上传设置校验/规范化（纯逻辑）。</summary>
public static class ImageHostRules
{
    public const int MaxUrlLength = 2048;
    public const int MaxHeadersLength = 8192;
    public const int MaxFieldNameLength = 128;
    public const int MaxLinkPathLength = 256;
    public const string DefaultFieldName = "file";

    /// <summary>规范化上传地址：空/空白允许（返回空串）；非空必须为 http/https 绝对 URL，禁止内部空白/控制字符。</summary>
    public static bool TryNormalizeUrl(string? value, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxUrlLength)
        {
            error = Loc.F($"过长（最多 {MaxUrlLength} 个字符）");
            return false;
        }

        for (int i = 0; i < trimmed.Length; i++)
        {
            if (char.IsControl(trimmed[i]) || char.IsWhiteSpace(trimmed[i]))
            {
                error = Loc.T("不能包含空白或控制字符");
                return false;
            }
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrEmpty(uri.Host))
        {
            error = Loc.T("仅支持 http/https 绝对地址");
            return false;
        }

        normalized = trimmed;
        return true;
    }

    /// <summary>规范化请求头多行文本：统一换行为 \n、去空行与首尾空白；每行必须为 Name: Value（合法 header 名）。</summary>
    public static bool TryNormalizeHeaders(string? value, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        string unfolded = value.Replace("\r\n", "\n").Replace('\r', '\n');
        if (unfolded.Length > MaxHeadersLength)
        {
            error = Loc.F($"过长（最多 {MaxHeadersLength} 个字符）");
            return false;
        }

        var lines = new List<string>();
        string[] rawLines = unfolded.Split('\n');
        for (int i = 0; i < rawLines.Length; i++)
        {
            string line = rawLines[i].Trim();
            if (line.Length == 0)
            {
                continue;
            }

            for (int c = 0; c < line.Length; c++)
            {
                if (char.IsControl(line[c]))
                {
                    error = Loc.F($"第 {i + 1} 行包含控制字符");
                    return false;
                }
            }

            int colon = line.IndexOf(':');
            if (colon <= 0)
            {
                error = Loc.F($"第 {i + 1} 行格式无效（应为 Name: Value）");
                return false;
            }

            string name = line[..colon].Trim();
            string headerValue = line[(colon + 1)..].Trim();
            if (!IsValidHeaderName(name))
            {
                error = Loc.F($"第 {i + 1} 行请求头名称无效");
                return false;
            }

            lines.Add(headerValue.Length == 0 ? name + ":" : name + ": " + headerValue);
        }

        normalized = string.Join("\n", lines);
        return true;
    }

    /// <summary>规范化 multipart 文件字段名：空白→file；禁止控制字符、引号、反斜杠；最长 128。</summary>
    public static bool TryNormalizeFieldName(string? value, out string normalized, out string? error)
    {
        normalized = DefaultFieldName;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxFieldNameLength)
        {
            error = Loc.F($"过长（最多 {MaxFieldNameLength} 个字符）");
            return false;
        }

        foreach (char c in trimmed)
        {
            if (char.IsControl(c) || c == '"' || c == '\\')
            {
                error = Loc.T("不能包含引号、反斜杠或控制字符");
                return false;
            }
        }

        normalized = trimmed;
        return true;
    }

    /// <summary>规范化响应链接 dot 路径：空允许；最长 256；无空白/控制字符；支持 data.url、a.b[0].c、$.data.url。</summary>
    public static bool TryNormalizeLinkPath(string? value, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxLinkPathLength)
        {
            error = Loc.F($"过长（最多 {MaxLinkPathLength} 个字符）");
            return false;
        }

        foreach (char c in trimmed)
        {
            if (char.IsControl(c) || char.IsWhiteSpace(c))
            {
                error = Loc.T("不能包含空白或控制字符");
                return false;
            }
        }

        if (!ImageHostResponse.TryParsePath(trimmed, out _))
        {
            error = Loc.T("dot 路径格式无效（示例 data.url）");
            return false;
        }

        normalized = trimmed;
        return true;
    }

    internal static bool IsValidHeaderName(string name)
    {
        if (name.Length == 0)
        {
            return false;
        }

        foreach (char c in name)
        {
            if (c <= 32 || c >= 127)
            {
                return false;
            }

            if ("()<>@,;:\\\"/[]?={}".IndexOf(c) >= 0)
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>v0.19 请求头多行文本解析。</summary>
public static class ImageHostHeaders
{
    public static bool TryParse(string? headersText, out IReadOnlyList<ImageHostHeader> headers, out string? error)
    {
        headers = Array.Empty<ImageHostHeader>();
        if (!ImageHostRules.TryNormalizeHeaders(headersText, out string normalized, out error))
        {
            return false;
        }

        if (normalized.Length == 0)
        {
            return true;
        }

        var list = new List<ImageHostHeader>();
        foreach (string line in normalized.Split('\n'))
        {
            int colon = line.IndexOf(':');
            string name = line[..colon].Trim();
            string value = line[(colon + 1)..].Trim();
            list.Add(new ImageHostHeader(name, value));
        }

        headers = list.AsReadOnly();
        return true;
    }
}

/// <summary>v0.19 动作日志脱敏字段（绝不输出命令/URL/请求头原文）。</summary>
public static class ActionLogFields
{
    public static string CommandSummary(string? command) => $"command_chars={(command ?? string.Empty).Length}";

    public static string UrlSummary(string? url)
    {
        string text = url ?? string.Empty;
        return text.Length == 0 ? "url_configured=False url_chars=0" : $"url_configured=True url_chars={text.Length}";
    }

    public static string HeadersSummary(string? headers)
    {
        string text = headers ?? string.Empty;
        int lines = 0;
        foreach (string line in text.Split('\n'))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                lines++;
            }
        }

        return $"headers_configured={(lines > 0)} header_lines={lines} headers_chars={text.Trim().Length}";
    }
}

/// <summary>v0.19 动作临时文件路径与流水号。</summary>
public static class ActionPaths
{
    private static int _sequence;

    public static int NextSequence() => Interlocked.Increment(ref _sequence);

    public static string GetTempActionsDirectory(string tempRoot) =>
        Path.Combine(tempRoot, "XhaiScreenCapture", "actions");

    public static string BuildTempImagePath(string tempRoot, DateTime localTime, int sequence) =>
        BuildTempImagePathInDirectory(GetTempActionsDirectory(tempRoot), localTime, sequence);

    /// <summary>在指定 actions 目录生成动作临时图像路径（便携模式指向 XhaiScreenCapture-data\actions）。</summary>
    public static string BuildTempImagePathInDirectory(string actionsDirectory, DateTime localTime, int sequence)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionsDirectory);
        string fileName = $"action_{localTime:yyyyMMdd_HHmmss_fff}_{Math.Max(1, sequence)}.png";
        return Path.Combine(actionsDirectory, fileName);
    }
}

/// <summary>v0.19 自定义命令文本处理：stdout 规范化/摘要/结果气泡。</summary>
public static class CustomCommandText
{
    public const int BalloonSummaryMaxChars = 80;

    /// <summary>stdout 写入剪贴板前的规范化：trim（保留内部换行）；空白返回空串。</summary>
    public static string NormalizeClipboardText(string? stdout) => (stdout ?? string.Empty).Trim();

    /// <summary>气泡摘要：换行折叠为空格、连续空白折叠、去首尾空白；超过 maxChars 截断并追加省略号（总长不超过 maxChars）。</summary>
    public static string Summarize(string? text, int maxChars = BalloonSummaryMaxChars)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        if (maxChars < 2)
        {
            maxChars = 2;
        }

        var builder = new StringBuilder();
        bool pendingSpace = false;
        foreach (char raw in text)
        {
            if (char.IsWhiteSpace(raw) || char.IsControl(raw))
            {
                if (builder.Length > 0)
                {
                    pendingSpace = true;
                }

                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(raw);
        }

        string collapsed = builder.ToString();
        if (collapsed.Length <= maxChars)
        {
            return collapsed;
        }

        return collapsed[..(maxChars - 1)] + "…";
    }

    public static string BuildSuccessMessage(string? stdout)
    {
        string summary = Summarize(stdout);
        return summary.Length == 0 ? Loc.T("自定义动作已执行") : Loc.F($"自定义动作已执行：{summary}");
    }

    public static string BuildFailureMessage(CustomCommandRunResult result, int timeoutSeconds = ActionTimeouts.DefaultTimeoutSeconds)
    {
        if (result.TimedOut)
        {
            return Loc.F($"自定义动作执行失败：超时（{timeoutSeconds} 秒）");
        }

        if (result.StartError is not null || result.ExitCode < 0)
        {
            return Loc.T("自定义动作执行失败：无法启动命令");
        }

        return Loc.F($"自定义动作执行失败：退出码 {result.ExitCode}");
    }
}
