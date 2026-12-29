using System.Text;
using System.Text.Json;
using XhaiScreenCapture.Core.Export;

namespace XhaiScreenCapture.Core.Actions;

/// <summary>multipart/form-data 请求体与 Content-Type。</summary>
public sealed record ImageHostMultipart(string ContentType, byte[] Body);

/// <summary>v0.19 图床上传 multipart 请求构建与上传文件名生成（纯逻辑）。</summary>
public static class ImageHostRequest
{
    public const string PngContentType = "image/png";

    public static string CreateBoundary() => "----XhaiBoundary" + Guid.NewGuid().ToString("N");

    /// <summary>构建单文件 multipart/form-data 请求体（字段名/文件名/PNG 字节/边界）。</summary>
    public static ImageHostMultipart BuildMultipart(string fieldName, string fileName, byte[] fileBytes, string boundary)
    {
        ArgumentNullException.ThrowIfNull(fileBytes);
        if (string.IsNullOrWhiteSpace(boundary))
        {
            throw new ArgumentException("boundary 不能为空。", nameof(boundary));
        }

        string safeField = EscapeDispositionValue(string.IsNullOrWhiteSpace(fieldName) ? ImageHostRules.DefaultFieldName : fieldName);
        string safeFileName = EscapeDispositionValue(string.IsNullOrWhiteSpace(fileName) ? "image.png" : fileName);

        string header = $"--{boundary}\r\n" +
                        $"Content-Disposition: form-data; name=\"{safeField}\"; filename=\"{safeFileName}\"\r\n" +
                        $"Content-Type: {PngContentType}\r\n\r\n";
        byte[] headerBytes = Encoding.UTF8.GetBytes(header);
        byte[] footerBytes = Encoding.UTF8.GetBytes($"\r\n--{boundary}--\r\n");

        var body = new byte[headerBytes.Length + fileBytes.Length + footerBytes.Length];
        Buffer.BlockCopy(headerBytes, 0, body, 0, headerBytes.Length);
        Buffer.BlockCopy(fileBytes, 0, body, headerBytes.Length, fileBytes.Length);
        Buffer.BlockCopy(footerBytes, 0, body, headerBytes.Length + fileBytes.Length, footerBytes.Length);
        return new ImageHostMultipart($"multipart/form-data; boundary={boundary}", body);
    }

    /// <summary>按文件名模板/时间生成上传文件名（固定 .png 扩展名，贴图/历史等无关联窗口传空）。</summary>
    public static string BuildUploadFileName(
        DateTime localTime,
        CaptureFileType fileType,
        string? template,
        int width,
        int height,
        int sequence = 1) =>
        CaptureNaming.FormatFileName(localTime, fileType, template, sequence, SaveFormat.Png, width, height, null, null);

    private static string EscapeDispositionValue(string value)
    {
        var builder = new StringBuilder(value.Length + 8);
        foreach (char c in value)
        {
            switch (c)
            {
                case '\r':
                case '\n':
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '"':
                    builder.Append("\\\"");
                    break;
                default:
                    builder.Append(c);
                    break;
            }
        }

        return builder.ToString();
    }
}

/// <summary>响应链接提取结果：Success=false 表示响应为空（失败）；ExtractedFromPath 表示是否按 dot 路径命中 JSON 字段。</summary>
public sealed record ImageHostLinkResult(bool Success, string Link, bool ExtractedFromPath, string? Error = null);

/// <summary>v0.19 图床响应解析：按 dot 路径从 JSON 提取链接，非 JSON/字段缺失或为空时回退整个响应文本（trim 后非空）。</summary>
public static class ImageHostResponse
{
    internal readonly record struct PathToken(bool IsIndex, string Name, int Index);

    public static ImageHostLinkResult ExtractLink(string? responseBody, string? linkPath)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return new ImageHostLinkResult(false, string.Empty, false, "响应为空");
        }

        string trimmed = responseBody.Trim();
        if (!string.IsNullOrWhiteSpace(linkPath) && TryParsePath(linkPath.Trim(), out List<PathToken> tokens))
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(trimmed);
                JsonElement current = document.RootElement;
                bool ok = true;
                foreach (PathToken token in tokens)
                {
                    if (token.IsIndex)
                    {
                        if (current.ValueKind != JsonValueKind.Array ||
                            token.Index < 0 ||
                            token.Index >= current.GetArrayLength())
                        {
                            ok = false;
                            break;
                        }

                        current = current[token.Index];
                    }
                    else
                    {
                        if (current.ValueKind != JsonValueKind.Object ||
                            !current.TryGetProperty(token.Name, out JsonElement next))
                        {
                            ok = false;
                            break;
                        }

                        current = next;
                    }
                }

                if (ok && current.ValueKind == JsonValueKind.String)
                {
                    string? value = current.GetString()?.Trim();
                    if (!string.IsNullOrEmpty(value))
                    {
                        return new ImageHostLinkResult(true, value, true);
                    }
                }
            }
            catch (JsonException)
            {
                // 非 JSON：回退整个响应文本。
            }
        }

        return new ImageHostLinkResult(true, trimmed, false);
    }

    internal static bool TryParsePath(string path, out List<PathToken> tokens)
    {
        tokens = new List<PathToken>();
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        string p = path.Trim();
        if (p[0] == '$')
        {
            p = p[1..];
            if (p.StartsWith('.'))
            {
                p = p[1..];
            }
        }

        if (p.Length == 0)
        {
            return false;
        }

        string[] parts = p.Split('.');
        foreach (string rawPart in parts)
        {
            if (rawPart.Length == 0)
            {
                return false;
            }

            int i = 0;
            int propStart = i;
            while (i < rawPart.Length && rawPart[i] != '[')
            {
                i++;
            }

            string property = rawPart[propStart..i];
            if (property.Length > 0)
            {
                foreach (char c in property)
                {
                    if (char.IsControl(c) || char.IsWhiteSpace(c))
                    {
                        return false;
                    }
                }

                tokens.Add(new PathToken(false, property, 0));
            }

            while (i < rawPart.Length)
            {
                if (rawPart[i] != '[')
                {
                    return false;
                }

                int close = rawPart.IndexOf(']', i + 1);
                if (close <= i + 1)
                {
                    return false;
                }

                string digits = rawPart[(i + 1)..close];
                foreach (char c in digits)
                {
                    if (c < '0' || c > '9')
                    {
                        return false;
                    }
                }

                if (!int.TryParse(digits, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int index))
                {
                    return false;
                }

                tokens.Add(new PathToken(true, string.Empty, index));
                i = close + 1;
            }
        }

        return tokens.Count > 0;
    }
}
