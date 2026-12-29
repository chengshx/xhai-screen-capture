namespace XhaiScreenCapture.Core.Qr;

/// <summary>
/// v0.17 二维码/条形码识别结果的纯逻辑辅助：
/// - 仅 http/https 绝对 URL 才允许「打开链接」；
/// - 多码内容去重（保持首次出现顺序）与复制全部的行拼接。
/// </summary>
public static class QrContents
{
    /// <summary>判断内容是否为可打开的 http/https 链接（去首尾空白后解析，要求非空主机）。</summary>
    public static bool IsHttpUrl(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        if (!Uri.TryCreate(text.Trim(), UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        if (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            && !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(uri.Host);
    }

    /// <summary>多码内容按顺序去重（空/纯空白项丢弃）。</summary>
    public static IReadOnlyList<string> Deduplicate(IEnumerable<string>? contents)
    {
        if (contents is null)
        {
            return Array.Empty<string>();
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        foreach (string raw in contents)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            if (seen.Add(raw))
            {
                result.Add(raw);
            }
        }

        return result;
    }

    /// <summary>复制全部：按行拼接（每码一行）。</summary>
    public static string JoinForCopy(IEnumerable<string>? contents)
    {
        if (contents is null)
        {
            return string.Empty;
        }

        return string.Join("\n", contents.Where(item => !string.IsNullOrEmpty(item)));
    }
}
