using System.IO;
using XhaiScreenCapture.Core.Storage;

namespace XhaiScreenCapture.App.Storage;

/// <summary>
/// v0.20 应用数据路径入口：启动时（AppLog.Initialize 之前）调用 <see cref="Initialize"/>，
/// 若可执行文件同目录存在 portable.txt，则用户数据全部改写到 exe 同目录 XhaiScreenCapture-data\；
/// 否则保持安装版行为（%APPDATA%\XhaiScreenCapture\settings.json、%LOCALAPPDATA%\XhaiScreenCapture\{app.log,history,pins}、
/// %TEMP%\XhaiScreenCapture\actions）。
/// </summary>
internal static class AppPaths
{
    private static AppStoragePaths? _paths;
    private static string? _exeDirectory;

    public static AppStoragePaths Paths => _paths ?? Resolve(GetExecutableDirectory());

    public static bool IsPortable => Paths.IsPortable;

    public static string ExeDirectory => _exeDirectory ?? GetExecutableDirectory();

    public static string RootDirectory => Paths.RootDirectory;

    public static string SettingsPath => Paths.SettingsPath;

    public static string LogDirectory => Paths.LogDirectory;

    public static string LogPath => Paths.LogPath;

    public static string HistoryDirectory => Paths.HistoryDirectory;

    public static string PinsDirectory => Paths.PinsDirectory;

    public static string ActionsDirectory => Paths.ActionsDirectory;

    public static string UpdateDirectory => Paths.UpdateDirectory;

    public static AppStoragePaths Initialize(string? exeDirectory = null)
    {
        string directory = string.IsNullOrWhiteSpace(exeDirectory) ? GetExecutableDirectory() : exeDirectory;
        _exeDirectory = Path.GetFullPath(directory);
        _paths = Resolve(_exeDirectory);
        return _paths;
    }

    public static string GetExecutableDirectory()
    {
        string? processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath))
        {
            string? directory = Path.GetDirectoryName(processPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                return Path.GetFullPath(directory);
            }
        }

        return Path.GetFullPath(AppContext.BaseDirectory);
    }

    private static AppStoragePaths Resolve(string exeDirectory) => PortableStorage.Resolve(
        exeDirectory,
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Path.GetTempPath());
}
