using System.Diagnostics;
using System.Text;
using XhaiScreenCapture.Core.Export;

namespace XhaiScreenCapture.Core.Actions;

/// <summary>v0.19 自定义命令模板展开：{file}（图像文件路径）、{type}（截图/长截图/贴图）、{w}/{h}（物理像素）。</summary>
public static class CustomCommandTemplate
{
    public static string Expand(string? template, string? filePath, CaptureFileType fileType, int width, int height)
    {
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        string typeLabel = CaptureNaming.GetTypeLabel(fileType);
        var builder = new StringBuilder(template.Length + 32);
        for (int i = 0; i < template.Length; i++)
        {
            char c = template[i];
            if (c != '{')
            {
                builder.Append(c);
                continue;
            }

            int close = template.IndexOf('}', i + 1);
            if (close < 0)
            {
                builder.Append(c);
                continue;
            }

            string token = template.Substring(i + 1, close - i - 1);
            builder.Append(token switch
            {
                "file" => filePath ?? string.Empty,
                "type" => typeLabel,
                "w" => width > 0 ? width.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty,
                "h" => height > 0 ? height.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty,
                _ => "{" + token + "}",
            });
            i = close;
        }

        return builder.ToString();
    }
}

/// <summary>自定义命令执行结果。</summary>
public sealed record CustomCommandRunResult(
    bool Success,
    bool TimedOut,
    int ExitCode,
    string Stdout,
    string Stderr,
    long ElapsedMs,
    string? StartError = null);

/// <summary>v0.19 自定义命令执行器：cmd.exe /d /s /c 异步执行，重定向 stdout/stderr，超时强杀进程树。</summary>
public static class CustomCommandRunner
{
    public static async Task<CustomCommandRunResult> RunAsync(string commandLine, TimeSpan timeout, string? workingDirectory = null)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return new CustomCommandRunResult(false, false, -1, string.Empty, string.Empty, 0, "empty-command");
        }

        TimeSpan effectiveTimeout = timeout <= TimeSpan.Zero ? TimeSpan.FromSeconds(ActionTimeouts.DefaultTimeoutSeconds) : timeout;
        var stopwatch = Stopwatch.StartNew();
        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/d /s /c \"" + commandLine + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = string.IsNullOrWhiteSpace(workingDirectory) ? Path.GetTempPath() : workingDirectory,
        };

        Process? process = null;
        try
        {
            process = new Process { StartInfo = startInfo };
            if (!process.Start())
            {
                return new CustomCommandRunResult(false, false, -1, string.Empty, string.Empty, stopwatch.ElapsedMilliseconds, "start-failed");
            }
        }
        catch (Exception ex)
        {
            process?.Dispose();
            return new CustomCommandRunResult(false, false, -1, string.Empty, string.Empty, stopwatch.ElapsedMilliseconds, ex.GetType().Name);
        }

        using (process)
        {
            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
            Task<string> stderrTask = process.StandardError.ReadToEndAsync();
            using var cts = new CancellationTokenSource(effectiveTimeout);
            try
            {
                await process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                        process.WaitForExit(1000);
                    }
                }
                catch
                {
                    // 超时强杀失败也按超时返回。
                }

                return new CustomCommandRunResult(false, true, -1, string.Empty, string.Empty, stopwatch.ElapsedMilliseconds);
            }

            string stdout = string.Empty;
            string stderr = string.Empty;
            try
            {
                stdout = await stdoutTask.ConfigureAwait(false);
            }
            catch
            {
                stdout = string.Empty;
            }

            try
            {
                stderr = await stderrTask.ConfigureAwait(false);
            }
            catch
            {
                stderr = string.Empty;
            }

            int exitCode = process.ExitCode;
            return new CustomCommandRunResult(exitCode == 0, false, exitCode, stdout, stderr, stopwatch.ElapsedMilliseconds);
        }
    }
}
