using System.Globalization;
using System.Text.Json;

namespace XhaiScreenCapture.Core.Upgrade;

/// <summary>更新可用性判定结果。</summary>
public enum UpdateAvailability
{
    UpToDate,
    Available,
    Skipped,
}

/// <summary>
/// v0.23 latest.json 解析与版本判定（纯逻辑）：
/// - 必填：version（AppVersionComparer 可解析）、url（http/https 绝对地址）、sha256（64 位 hex，大小写不敏感）；
/// - 可选：size（正整数）、notes（字符串）、minVersion（版本号）、force（布尔）、publishedAt（字符串）；缺省忽略；
/// - 坏 JSON/非对象/字段类型或值无效返回 false + 中文错误描述；未知字段忽略。
/// </summary>
public static class UpdateManifestParser
{
    public const int MaxNotesLength = 8000;
    public const int MaxPublishedAtLength = 64;

    public static bool TryParse(string? json, out UpdateManifest? manifest, out string error)
    {
        manifest = null;
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "更新清单为空";
            return false;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            error = "更新清单 JSON 无效：" + ex.Message;
            return false;
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "更新清单根节点不是对象";
                return false;
            }

            if (!TryGetRequiredString(root, "version", out string version, out error))
            {
                error = "version " + error;
                return false;
            }

            version = version.Trim();
            if (!AppVersionComparer.TryParse(version, out _))
            {
                error = "version 无效（需为版本号，如 0.23.1）";
                return false;
            }

            if (!TryGetRequiredString(root, "url", out string rawUrl, out error))
            {
                error = "url " + error;
                return false;
            }

            if (!UpdateFeedRules.TryNormalizeHttpUrl(rawUrl, out string url, out string? urlError))
            {
                error = "url 无效（" + (urlError ?? "仅支持 http/https 绝对地址") + "）";
                return false;
            }

            if (!TryGetRequiredString(root, "sha256", out string rawSha, out error))
            {
                error = "sha256 " + error;
                return false;
            }

            string? sha = UpdateVerifier.NormalizeSha256Hex(rawSha);
            if (sha is null)
            {
                error = "sha256 无效（需为 64 位十六进制字符串）";
                return false;
            }

            long? size = null;
            if (TryGetProperty(root, "size", out JsonElement sizeElement) && sizeElement.ValueKind != JsonValueKind.Null)
            {
                if (sizeElement.ValueKind != JsonValueKind.Number || !sizeElement.TryGetInt64(out long parsedSize) || parsedSize <= 0)
                {
                    error = "size 无效（需为正整数，单位字节）";
                    return false;
                }

                size = parsedSize;
            }

            string notes = string.Empty;
            if (TryGetProperty(root, "notes", out JsonElement notesElement) && notesElement.ValueKind != JsonValueKind.Null)
            {
                if (notesElement.ValueKind != JsonValueKind.String)
                {
                    error = "notes 无效（需为字符串）";
                    return false;
                }

                notes = notesElement.GetString() ?? string.Empty;
                if (notes.Length > MaxNotesLength)
                {
                    error = $"notes 过长（最多 {MaxNotesLength} 个字符）";
                    return false;
                }
            }

            string? minVersion = null;
            if (TryGetProperty(root, "minVersion", out JsonElement minVersionElement) && minVersionElement.ValueKind != JsonValueKind.Null)
            {
                if (minVersionElement.ValueKind != JsonValueKind.String)
                {
                    error = "minVersion 无效（需为版本号字符串）";
                    return false;
                }

                string rawMin = (minVersionElement.GetString() ?? string.Empty).Trim();
                if (rawMin.Length > 0)
                {
                    if (!AppVersionComparer.TryParse(rawMin, out _))
                    {
                        error = "minVersion 无效（需为版本号，如 0.20.0）";
                        return false;
                    }

                    minVersion = rawMin;
                }
            }

            bool force = false;
            if (TryGetProperty(root, "force", out JsonElement forceElement) && forceElement.ValueKind != JsonValueKind.Null)
            {
                if (forceElement.ValueKind == JsonValueKind.True)
                {
                    force = true;
                }
                else if (forceElement.ValueKind == JsonValueKind.False)
                {
                    force = false;
                }
                else
                {
                    error = "force 无效（需为布尔值 true/false）";
                    return false;
                }
            }

            string? publishedAt = null;
            if (TryGetProperty(root, "publishedAt", out JsonElement publishedElement) && publishedElement.ValueKind != JsonValueKind.Null)
            {
                if (publishedElement.ValueKind != JsonValueKind.String)
                {
                    error = "publishedAt 无效（需为字符串）";
                    return false;
                }

                string rawPublished = (publishedElement.GetString() ?? string.Empty).Trim();
                if (rawPublished.Length > MaxPublishedAtLength)
                {
                    error = $"publishedAt 过长（最多 {MaxPublishedAtLength} 个字符）";
                    return false;
                }

                publishedAt = rawPublished.Length == 0 ? null : rawPublished;
            }

            manifest = new UpdateManifest(version, url, sha, size, notes, minVersion, force, publishedAt);
            return true;
        }
    }

    private static bool TryGetRequiredString(JsonElement root, string name, out string value, out string error)
    {
        value = string.Empty;
        error = string.Empty;
        if (!TryGetProperty(root, name, out JsonElement element))
        {
            error = "缺失";
            return false;
        }

        if (element.ValueKind != JsonValueKind.String)
        {
            error = "字段类型无效（需为字符串）";
            return false;
        }

        string raw = (element.GetString() ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            error = "不能为空";
            return false;
        }

        value = raw;
        return true;
    }

    private static bool TryGetProperty(JsonElement root, string name, out JsonElement value)
    {
        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}

/// <summary>v0.23 版本判定：复用 AppVersionComparer；跳过版本按版本号等价比较（0.23.0 与 0.23.0.0 等价）。</summary>
public static class UpdateVersionRules
{
    public static UpdateAvailability Evaluate(UpdateManifest manifest, string currentVersion, string? skippedVersion)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (!AppVersionComparer.TryParse(manifest.Version, out Version candidate))
        {
            throw new ArgumentException("更新清单版本号无效。", nameof(manifest));
        }

        if (!AppVersionComparer.TryParse(currentVersion, out Version current))
        {
            throw new ArgumentException("当前版本号无效。", nameof(currentVersion));
        }

        if (candidate.CompareTo(current) <= 0)
        {
            return UpdateAvailability.UpToDate;
        }

        if (!string.IsNullOrWhiteSpace(skippedVersion)
            && AppVersionComparer.TryParse(skippedVersion, out Version skipped)
            && skipped.CompareTo(candidate) == 0)
        {
            return UpdateAvailability.Skipped;
        }

        return UpdateAvailability.Available;
    }

    /// <summary>当前版本是否低于清单 minVersion（需提示至少升级到 minVersion）。</summary>
    public static bool IsBelowMinimum(string currentVersion, string? minVersion)
    {
        if (string.IsNullOrWhiteSpace(minVersion))
        {
            return false;
        }

        if (!AppVersionComparer.TryParse(currentVersion, out Version current)
            || !AppVersionComparer.TryParse(minVersion, out Version minimum))
        {
            return false;
        }

        return current.CompareTo(minimum) < 0;
    }
}

/// <summary>v0.23 更新完成后自动重启参数（纯逻辑，便于主程序与包装脚本一致）。</summary>
public static class UpdateLaunchArgs
{
    public const string AfterUpdatePrefix = "--after-update";
    public const string AfterUpdateFailedPrefix = "--after-update-failed";

    public static string BuildAfterUpdateArgument(string? expectedVersion)
    {
        string version = (expectedVersion ?? string.Empty).Trim();
        return version.Length == 0 ? AfterUpdatePrefix : AfterUpdatePrefix + "=" + version;
    }

    public static string BuildAfterUpdateFailedArgument(string installerPath)
    {
        string path = (installerPath ?? string.Empty).Trim();
        return path.Length == 0 ? AfterUpdateFailedPrefix : AfterUpdateFailedPrefix + "=" + path;
    }

    /// <summary>解析 --after-update[=expectedVersion]；expectedVersion 为空表示未指定。</summary>
    public static bool TryParseAfterUpdate(IEnumerable<string> args, out string? expectedVersion)
    {
        expectedVersion = null;
        foreach (string raw in args)
        {
            string arg = (raw ?? string.Empty).Trim();
            if (string.Equals(arg, AfterUpdatePrefix, StringComparison.OrdinalIgnoreCase))
            {
                expectedVersion = string.Empty;
                return true;
            }

            if (arg.StartsWith(AfterUpdatePrefix + "=", StringComparison.OrdinalIgnoreCase))
            {
                expectedVersion = arg[(AfterUpdatePrefix.Length + 1)..].Trim().Trim('"').Trim();
                return true;
            }
        }

        return false;
    }

    /// <summary>解析 --after-update-failed[=installerPath]（路径可能由命令行引号包裹，统一去掉外层引号）。</summary>
    public static bool TryParseAfterUpdateFailed(IEnumerable<string> args, out string? installerPath)
    {
        installerPath = null;
        foreach (string raw in args)
        {
            string arg = (raw ?? string.Empty).Trim();
            if (string.Equals(arg, AfterUpdateFailedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                installerPath = string.Empty;
                return true;
            }

            if (arg.StartsWith(AfterUpdateFailedPrefix + "=", StringComparison.OrdinalIgnoreCase))
            {
                installerPath = arg[(AfterUpdateFailedPrefix.Length + 1)..].Trim().Trim('"').Trim();
                return true;
            }
        }

        return false;
    }
}
