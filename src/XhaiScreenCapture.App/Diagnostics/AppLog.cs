using System.Diagnostics;
using System.IO;
using System.Text;
using XhaiScreenCapture.Core.Branding;

namespace XhaiScreenCapture.App.Diagnostics;

/// <summary>轻量文件日志（%LOCALAPPDATA%\XhaiScreenCapture\app.log），用于排障与自动化验收。</summary>
internal static class AppLog
{
    private static readonly object Gate = new();
    private static string? _path;

    public static string LogDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "XhaiScreenCapture");

    public static string LogPath => _path ?? Path.Combine(LogDirectory, "app.log");

    public static void Initialize()
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            _path = Path.Combine(LogDirectory, "app.log");
            if (File.Exists(_path) && new FileInfo(_path).Length > 2_000_000)
            {
                File.Delete(_path);
            }
        }
        catch
        {
            // 日志失败不能影响主流程。
        }

        Info($"app-start name=\"{AppBrand.Name}\" version={AppBrand.Version} pid={Environment.ProcessId}");
    }

    public static void Info(string message) => Write("INFO ", message, null);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private static void Write(string level, string message, Exception? exception)
    {
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";
        if (exception is not null)
        {
            line += Environment.NewLine + exception;
        }

        Debug.WriteLine(line);
        lock (Gate)
        {
            try
            {
                string path = LogPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                writer.WriteLine(line);
            }
            catch
            {
                // 日志失败不能影响主流程。
            }
        }
    }
}
