namespace XhaiScreenCapture.Core.Export;

/// <summary>
/// v0.15 自动动作规则（纯逻辑，便于单测）：
/// - 保存时同时复制：仅对真实保存生效，不对由「复制时自动保存」产生的保存生效；
/// - 复制时自动保存：仅对真实复制生效，不对由「保存时同时复制」产生的复制生效（防递归）；
/// - 自动保存文件名冲突时从 _2、_3… 依次追加序号，绝不覆盖已有文件。
/// </summary>
public static class AutoActionPolicy
{
    public const int MaxCollisionAttempts = 1000;

    /// <summary>某次保存成功后是否应同时复制到剪贴板；isAutoSave=true 表示该保存由「复制时自动保存」触发。</summary>
    public static bool ShouldCopyAfterSave(bool copyOnSave, bool saveSucceeded, bool isAutoSave = false) =>
        copyOnSave && saveSucceeded && !isAutoSave;

    /// <summary>某次复制成功后是否应自动保存；isCopyOnSave=true 表示该复制由「保存时同时复制」触发。</summary>
    public static bool ShouldAutoSaveAfterCopy(bool autoSaveOnCopy, bool copySucceeded, bool isCopyOnSave = false) =>
        autoSaveOnCopy && copySucceeded && !isCopyOnSave;

    private static readonly string[] KnownImageExtensions = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };

    /// <summary>
    /// 在 directory 中为 fileName 解析一个不存在的路径（v0.18 支持 .png/.jpg/.jpeg/.webp，无已知扩展名时沿用 .png）：
    /// 原始名可用则返回原名；否则在扩展名前追加 _2、_3…（最多 MaxCollisionAttempts 次）。
    /// </summary>
    public static string ResolveUniquePath(string directory, string fileName, Func<string, bool>? exists = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        exists ??= File.Exists;

        string safeName = Path.GetFileName(fileName);
        string extension = ".png";
        foreach (string known in KnownImageExtensions)
        {
            if (safeName.EndsWith(known, StringComparison.OrdinalIgnoreCase))
            {
                extension = safeName[^known.Length..];
                break;
            }
        }

        string baseName = safeName.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? safeName[..^extension.Length] : safeName;
        string fullDirectory = Path.GetFullPath(directory);
        if (baseName.Length == 0)
        {
            baseName = "image";
        }

        for (int attempt = 1; attempt <= MaxCollisionAttempts; attempt++)
        {
            string candidateName = attempt == 1 ? baseName + extension : $"{baseName}_{attempt}{extension}";
            string candidate = Path.Combine(fullDirectory, candidateName);
            if (!exists(candidate))
            {
                return candidate;
            }
        }

        throw new IOException($"无法为 {fileName} 生成不冲突的文件名（尝试 {MaxCollisionAttempts} 次）。");
    }
}
