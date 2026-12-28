using System.Globalization;

namespace XhaiScreenCapture.Core.Upgrade;

/// <summary>已安装版本相对当前安装包版本的关系。</summary>
public enum InstalledRelation
{
    Older,
    Same,
    Newer,
}

/// <summary>
/// 安装器升级检测的纯逻辑辅助（与 installer/xhai-screen-capture.iss 中的 Pascal 实现保持同一规则）：
/// - 版本号接受 1–4 段数字（"0.3"、"0.3.0"、"0.3.0.0"），忽略前导 v/V 与 -beta/+build 后缀；
/// - 无法解析的已安装版本（旧版未记录 DisplayVersion）按「旧版本」处理，installedVersionKnown=false；
/// - 安装目录规范化：去首尾空白与包裹引号、去末尾反斜杠（盘符根目录除外），比较时忽略大小写。
/// </summary>
public static class AppVersionComparer
{
    public static bool TryParse(string? text, out Version version)
    {
        version = new Version(0, 0, 0, 0);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string value = text.Trim();
        if (value.StartsWith('v') || value.StartsWith('V'))
        {
            value = value[1..].TrimStart();
        }

        int suffix = value.IndexOfAny(new[] { '-', '+', ' ' });
        if (suffix >= 0)
        {
            value = value[..suffix];
        }

        if (value.Length == 0)
        {
            return false;
        }

        string[] parts = value.Split('.');
        if (parts.Length is < 1 or > 4)
        {
            return false;
        }

        int[] numbers = new int[4];
        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i];
            if (part.Length == 0)
            {
                return false;
            }

            foreach (char c in part)
            {
                if (c is < '0' or > '9')
                {
                    return false;
                }
            }

            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out numbers[i]) || numbers[i] < 0)
            {
                return false;
            }
        }

        version = new Version(numbers[0], numbers[1], numbers[2], numbers[3]);
        return true;
    }

    /// <summary>判断已安装版本相对新版本的关系；无法解析的已安装版本视为较旧的未知版本。</summary>
    public static InstalledRelation Classify(string? installedVersion, string? newVersion, out bool installedVersionKnown)
    {
        if (!TryParse(newVersion, out Version target))
        {
            throw new ArgumentException("新版本号无效。", nameof(newVersion));
        }

        if (!TryParse(installedVersion, out Version installed))
        {
            installedVersionKnown = false;
            return InstalledRelation.Older;
        }

        installedVersionKnown = true;
        int comparison = installed.CompareTo(target);
        return comparison < 0 ? InstalledRelation.Older : comparison > 0 ? InstalledRelation.Newer : InstalledRelation.Same;
    }

    /// <summary>规范化安装目录：去空白/引号、去末尾反斜杠（盘符根目录保留）。空或无效返回 null。</summary>
    public static string? NormalizeDirectoryPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        string value = path.Trim().Trim('"').Trim();
        if (value.Length == 0)
        {
            return null;
        }

        value = value.Replace('/', '\\');
        while (value.Length > 3 && value.EndsWith('\\'))
        {
            value = value[..^1];
        }

        return value;
    }

    public static bool AreSameDirectory(string? left, string? right)
    {
        string? a = NormalizeDirectoryPath(left);
        string? b = NormalizeDirectoryPath(right);
        return a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
