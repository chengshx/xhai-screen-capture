using System.Security.Cryptography;

namespace XhaiScreenCapture.Core.Upgrade;

/// <summary>v0.23 更新包完整性校验（纯逻辑）：大小与 SHA-256（64 位 hex，大小写不敏感）。</summary>
public static class UpdateVerifier
{
    public const int Sha256HexLength = 64;

    public static bool IsValidSha256Hex(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string trimmed = value.Trim();
        if (trimmed.Length != Sha256HexLength)
        {
            return false;
        }

        foreach (char c in trimmed)
        {
            bool hex = c is >= '0' and <= '9' or >= 'a' and <= 'f' or >= 'A' and <= 'F';
            if (!hex)
            {
                return false;
            }
        }

        return true;
    }

    public static string? NormalizeSha256Hex(string? value) =>
        IsValidSha256Hex(value) ? value!.Trim().ToLowerInvariant() : null;

    public static string ComputeSha256Hex(ReadOnlySpan<byte> data)
    {
        byte[] hash = SHA256.HashData(data);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string ComputeSha256Hex(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return ComputeSha256Hex(data.AsSpan());
    }

    public static string ComputeSha256Hex(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var sha = SHA256.Create();
        byte[] hash = sha.ComputeHash(stream);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string ComputeFileSha256Hex(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return ComputeSha256Hex(stream);
    }

    public static bool VerifyFile(string path, long? expectedSize, string? expectedSha256, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            error = "更新包文件不存在";
            return false;
        }

        if (!IsValidSha256Hex(expectedSha256))
        {
            error = "清单缺少有效的 SHA-256";
            return false;
        }

        long actualSize;
        try
        {
            actualSize = new FileInfo(path).Length;
        }
        catch (Exception ex)
        {
            error = "无法读取更新包大小：" + ex.Message;
            return false;
        }

        if (expectedSize is long size && actualSize != size)
        {
            error = $"文件大小不一致（期望 {size}，实际 {actualSize}）";
            return false;
        }

        string actualHash;
        try
        {
            actualHash = ComputeFileSha256Hex(path);
        }
        catch (Exception ex)
        {
            error = "无法计算更新包 SHA-256：" + ex.Message;
            return false;
        }

        string expected = expectedSha256!.Trim();
        if (!string.Equals(actualHash, expected, StringComparison.OrdinalIgnoreCase))
        {
            error = "SHA-256 不一致";
            return false;
        }

        return true;
    }

    public static bool VerifyBytes(ReadOnlySpan<byte> data, long? expectedSize, string? expectedSha256, out string error)
    {
        error = string.Empty;
        if (!IsValidSha256Hex(expectedSha256))
        {
            error = "清单缺少有效的 SHA-256";
            return false;
        }

        if (expectedSize is long size && data.Length != size)
        {
            error = $"文件大小不一致（期望 {size}，实际 {data.Length}）";
            return false;
        }

        string actualHash = ComputeSha256Hex(data);
        if (!string.Equals(actualHash, expectedSha256!.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            error = "SHA-256 不一致";
            return false;
        }

        return true;
    }
}
