namespace XhaiScreenCapture.Core.Upgrade;

/// <summary>
/// v0.23 在线更新源地址规则（纯逻辑）：
/// - 默认更新源为 GitHub Releases 的 latest.json；设置 updateFeedUrl 为空表示使用内置默认源；
/// - 非空自定义更新源仅接受 http/https 绝对地址（最长 2048 字符，不允许控制字符），便于本地/企业镜像测试。
/// </summary>
public static class UpdateFeedRules
{
    public const string DefaultFeedUrl = "https://github.com/chengshx/xhai-screen-capture/releases/latest/download/latest.json";
    public const string ReleasesPageUrl = "https://github.com/chengshx/xhai-screen-capture/releases/latest";
    public const int MaxUrlLength = 2048;

    /// <summary>把设置中保存的更新源解析为实际请求地址：空/非法均回退内置默认源。</summary>
    public static string ResolveFeedUrl(string? stored)
    {
        return TryNormalizeFeedUrl(stored, out string normalized, out _) && normalized.Length > 0
            ? normalized
            : DefaultFeedUrl;
    }

    /// <summary>规范化设置字段 updateFeedUrl：空白→空串（使用默认源）；非空必须是 http/https 绝对地址。</summary>
    public static bool TryNormalizeFeedUrl(string? value, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        return TryNormalizeHttpUrl(value, out normalized, out error);
    }

    /// <summary>校验并规范化 http/https 绝对 URL（用于更新源与 latest.json url 字段）。</summary>
    public static bool TryNormalizeHttpUrl(string? value, out string normalized, out string? error)
    {
        normalized = string.Empty;
        error = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            error = "地址为空";
            return false;
        }

        string trimmed = value.Trim();
        if (trimmed.Length > MaxUrlLength)
        {
            error = $"地址过长（最多 {MaxUrlLength} 个字符）";
            return false;
        }

        foreach (char c in trimmed)
        {
            if (char.IsControl(c))
            {
                error = "地址包含控制字符";
                return false;
            }
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri))
        {
            error = "必须是 http 或 https 绝对地址";
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            error = "仅支持 http / https 地址";
            return false;
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            error = "缺少主机名";
            return false;
        }

        normalized = trimmed;
        return true;
    }

    public static bool IsDefaultFeedUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value) && string.Equals(value.Trim(), DefaultFeedUrl, StringComparison.OrdinalIgnoreCase);
}
