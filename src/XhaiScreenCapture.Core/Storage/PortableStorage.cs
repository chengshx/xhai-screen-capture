namespace XhaiScreenCapture.Core.Storage;

/// <summary>v0.20 应用数据路径集合：便携模式全部落在 exe 同目录 XhaiScreenCapture-data\，安装模式沿用 AppData/LocalAppData/Temp。</summary>
public sealed record AppStoragePaths(
    bool IsPortable,
    string RootDirectory,
    string SettingsPath,
    string LogDirectory,
    string LogPath,
    string HistoryDirectory,
    string PinsDirectory,
    string ActionsDirectory)
{
    /// <summary>v0.23 更新下载目录：安装版为 %TEMP%\XhaiScreenCapture\update，便携版为数据目录下 update\。</summary>
    public string UpdateDirectory => IsPortable
        ? Path.Combine(RootDirectory, "update")
        : Path.Combine(Path.GetDirectoryName(ActionsDirectory) ?? Path.GetTempPath(), "update");
}

/// <summary>v0.20 便携模式路径解析（纯逻辑，便于单测）：exe 同目录存在 portable.txt 标记即启用便携存储。</summary>
public static class PortableStorage
{
    public const string PortableMarkerFileName = "portable.txt";
    public const string PortableDataDirectoryName = "XhaiScreenCapture-data";
    public const string AppFolderName = "XhaiScreenCapture";

    public static string GetMarkerPath(string exeDirectory) => Path.Combine(exeDirectory, PortableMarkerFileName);

    public static AppStoragePaths Resolve(
        string exeDirectory,
        string appDataDirectory,
        string localAppDataDirectory,
        string tempDirectory,
        Func<string, bool>? fileExists = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exeDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(appDataDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(localAppDataDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(tempDirectory);
        fileExists ??= File.Exists;

        string normalizedExeDirectory = Path.GetFullPath(exeDirectory);
        if (fileExists(GetMarkerPath(normalizedExeDirectory)))
        {
            string root = Path.Combine(normalizedExeDirectory, PortableDataDirectoryName);
            return new AppStoragePaths(
                IsPortable: true,
                RootDirectory: root,
                SettingsPath: Path.Combine(root, "settings.json"),
                LogDirectory: root,
                LogPath: Path.Combine(root, "app.log"),
                HistoryDirectory: Path.Combine(root, "history"),
                PinsDirectory: Path.Combine(root, "pins"),
                ActionsDirectory: Path.Combine(root, "actions"));
        }

        string appRoot = Path.Combine(Path.GetFullPath(appDataDirectory), AppFolderName);
        string localRoot = Path.Combine(Path.GetFullPath(localAppDataDirectory), AppFolderName);
        string tempRoot = Path.Combine(Path.GetFullPath(tempDirectory), AppFolderName);
        return new AppStoragePaths(
            IsPortable: false,
            RootDirectory: localRoot,
            SettingsPath: Path.Combine(appRoot, "settings.json"),
            LogDirectory: localRoot,
            LogPath: Path.Combine(localRoot, "app.log"),
            HistoryDirectory: Path.Combine(localRoot, "history"),
            PinsDirectory: Path.Combine(localRoot, "pins"),
            ActionsDirectory: Path.Combine(tempRoot, "actions"));
    }
}
