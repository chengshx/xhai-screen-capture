using System.Diagnostics;
using XhaiScreenCapture.Core.Ui;
using System.IO;
using System.Net.Http;
using System.Windows.Media.Imaging;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Storage;
using XhaiScreenCapture.App.Output;
using XhaiScreenCapture.Core.Actions;
using XhaiScreenCapture.Core.Export;
using XhaiScreenCapture.Core.History;
using XhaiScreenCapture.Core.Settings;

namespace XhaiScreenCapture;

/// <summary>v0.19 自定义命令动作与图床上传（异步执行、不阻塞 UI、不递归触发保存/复制/自动动作）。</summary>
public partial class XhaiApp
{
    private static readonly HttpClient ActionImageHostHttpClient = new() { Timeout = Timeout.InfiniteTimeSpan };

    private sealed class ActionImageContext
    {
        public ActionImageContext(
            BitmapSource image,
            bool frozen,
            byte[]? preEncodedPng,
            CaptureFileType fileType,
            string? savedPath,
            ActionEventKind eventKind,
            string source,
            AppSettings settings)
        {
            Image = image;
            Frozen = frozen;
            PreEncodedPng = preEncodedPng;
            FileType = fileType;
            SavedPath = savedPath;
            EventKind = eventKind;
            Source = source;
            Settings = settings;
        }

        public BitmapSource Image { get; }

        public bool Frozen { get; }

        public byte[]? PreEncodedPng { get; }

        public CaptureFileType FileType { get; }

        public string? SavedPath { get; }

        public ActionEventKind EventKind { get; }

        public string Source { get; }

        public AppSettings Settings { get; }

        public object Gate { get; } = new();

        public Task<byte[]?>? EncodeTask { get; set; }
    }

    /// <summary>
    /// 在真实保存或真实复制成功后调度 v0.19 动作（不处理自动保存/保存时复制的次级事件，也不由动作写剪贴板再次触发）。
    /// </summary>
    private void NotifyPostActions(BitmapSource image, CaptureFileType fileType, string? savedPath, ActionEventKind eventKind, string source)
    {
        ArgumentNullException.ThrowIfNull(image);
        AppSettings settings = _settings;
        bool runCustom = settings.CustomCommandEnabled
            && !string.IsNullOrWhiteSpace(settings.CustomCommand)
            && ActionTriggers.ShouldRunOnCustom(settings.CustomCommandTrigger, eventKind);
        bool runHost = settings.ImageHostEnabled
            && !string.IsNullOrWhiteSpace(settings.ImageHostUrl)
            && ActionTriggers.ShouldRunOnImageHost(settings.ImageHostTrigger, eventKind);
        if (!runCustom && !runHost)
        {
            return;
        }

        bool frozen = false;
        byte[]? preEncoded = null;
        try
        {
            if (image.IsFrozen)
            {
                frozen = true;
            }
            else if (image.CanFreeze)
            {
                image.Freeze();
                frozen = true;
            }
        }
        catch (Exception ex)
        {
            AppLog.Info($"event=action prepare freeze failed type={ex.GetType().Name}");
            frozen = false;
        }

        if (!frozen)
        {
            try
            {
                preEncoded = PngWriter.EncodeToBytes(image);
            }
            catch (Exception ex)
            {
                AppLog.Info($"event=action prepare png failed type={ex.GetType().Name}");
                return;
            }
        }

        var context = new ActionImageContext(image, frozen, preEncoded, fileType, savedPath, eventKind, source, settings);
        if (runCustom)
        {
            bool useSaved = eventKind == ActionEventKind.Save && !string.IsNullOrEmpty(savedPath);
            AppLog.Info($"event=custom-action scheduled source={source} event={eventKind.ToString().ToLowerInvariant()} type={CaptureNaming.GetTypeLabel(fileType)} file_kind={(useSaved ? "saved" : "temp")} w={image.PixelWidth} h={image.PixelHeight} {ActionLogFields.CommandSummary(settings.CustomCommand)}");
            _ = Task.Run(() => RunCustomActionAsync(context));
        }

        if (runHost)
        {
            AppLog.Info($"event=image-host scheduled source={source} event={eventKind.ToString().ToLowerInvariant()} type={CaptureNaming.GetTypeLabel(fileType)} w={image.PixelWidth} h={image.PixelHeight} {ActionLogFields.UrlSummary(settings.ImageHostUrl)} {ActionLogFields.HeadersSummary(settings.ImageHostHeaders)}");
            _ = Task.Run(() => RunImageHostAutoAsync(context));
        }
    }

    private async Task<byte[]> EncodeActionPngAsync(ActionImageContext context)
    {
        if (context.PreEncodedPng is not null)
        {
            return context.PreEncodedPng;
        }

        Task<byte[]?> task;
        lock (context.Gate)
        {
            context.EncodeTask ??= Task.Run(() =>
            {
                try
                {
                    return (byte[]?)PngWriter.EncodeToBytes(context.Image);
                }
                catch (Exception ex)
                {
                    AppLog.Info($"event=action png encode background failed type={ex.GetType().Name}");
                    return null;
                }
            });
            task = context.EncodeTask;
        }

        byte[]? bytes = await task.ConfigureAwait(false);
        if (bytes is not null)
        {
            return bytes;
        }

        // 极端情况下后台线程编码失败（例如图像线程亲和）：回退 UI 线程编码。
        return await Dispatcher.InvokeAsync(() => PngWriter.EncodeToBytes(context.Image)).Task.ConfigureAwait(false);
    }

    private Task<bool> TryCopyTextToClipboardAsync(string text)
    {
        return Dispatcher.InvokeAsync(() =>
        {
            try
            {
                ClipboardWriter.CopyText(text);
                return true;
            }
            catch (Exception ex)
            {
                AppLog.Error("action clipboard write failed", ex);
                return false;
            }
        }).Task;
    }

    private async Task ShowActionBalloonAsync(string title, string text, bool warning)
    {
        try
        {
            await Dispatcher.InvokeAsync(() =>
            {
                if (_exiting)
                {
                    return;
                }

                _tray?.ShowBalloon(title, text, warning);
            }).Task.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            AppLog.Info($"event=action balloon failed type={ex.GetType().Name}");
        }
    }

    private async Task RunCustomActionAsync(ActionImageContext context)
    {
        string command = context.Settings.CustomCommand;
        bool useSaved = context.EventKind == ActionEventKind.Save && !string.IsNullOrEmpty(context.SavedPath);
        try
        {
            string filePath;
            if (useSaved)
            {
                filePath = context.SavedPath!;
            }
            else
            {
                string tempPath = ActionPaths.BuildTempImagePathInDirectory(AppPaths.ActionsDirectory, DateTime.Now, ActionPaths.NextSequence());
                string? directory = Path.GetDirectoryName(tempPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                byte[] png = await EncodeActionPngAsync(context).ConfigureAwait(false);
                await File.WriteAllBytesAsync(tempPath, png).ConfigureAwait(false);
                filePath = tempPath;
            }

            string expanded = CustomCommandTemplate.Expand(command, filePath, context.FileType, context.Image.PixelWidth, context.Image.PixelHeight);
            AppLog.Info($"event=custom-action start source={context.Source} event={context.EventKind.ToString().ToLowerInvariant()} type={CaptureNaming.GetTypeLabel(context.FileType)} file_kind={(useSaved ? "saved" : "temp")} file_chars={filePath.Length} w={context.Image.PixelWidth} h={context.Image.PixelHeight} {ActionLogFields.CommandSummary(command)}");
            CustomCommandRunResult result = await CustomCommandRunner.RunAsync(expanded, TimeSpan.FromSeconds(ActionTimeouts.DefaultTimeoutSeconds)).ConfigureAwait(false);
            if (result.Success)
            {
                string stdout = CustomCommandText.NormalizeClipboardText(result.Stdout);
                bool copied = false;
                if (stdout.Length > 0)
                {
                    copied = await TryCopyTextToClipboardAsync(stdout).ConfigureAwait(false);
                }

                bool clipboardFailed = stdout.Length > 0 && !copied;
                string message = clipboardFailed ? Loc.T("自定义动作已执行，但 stdout 写入剪贴板失败") : CustomCommandText.BuildSuccessMessage(result.Stdout);
                AppLog.Info($"event=custom-action done source={context.Source} event={context.EventKind.ToString().ToLowerInvariant()} type={CaptureNaming.GetTypeLabel(context.FileType)} exit=0 elapsed_ms={result.ElapsedMs} stdout_chars={result.Stdout.Length} stderr_chars={result.Stderr.Length} clipboard_copied={copied} file_kind={(useSaved ? "saved" : "temp")}");
                await ShowActionBalloonAsync(Loc.T("自定义动作"), message, warning: clipboardFailed).ConfigureAwait(false);
            }
            else
            {
                string reason = result.TimedOut
                    ? "timeout"
                    : (result.StartError is not null || result.ExitCode < 0 ? "start-failed" : "exit-nonzero");
                AppLog.Info($"event=custom-action failed source={context.Source} event={context.EventKind.ToString().ToLowerInvariant()} type={CaptureNaming.GetTypeLabel(context.FileType)} reason={reason} timed_out={result.TimedOut} exit={result.ExitCode} elapsed_ms={result.ElapsedMs} stdout_chars={result.Stdout.Length} stderr_chars={result.Stderr.Length} {ActionLogFields.CommandSummary(command)}");
                string message = CustomCommandText.BuildFailureMessage(result, ActionTimeouts.DefaultTimeoutSeconds);
                await ShowActionBalloonAsync(Loc.T("自定义动作"), message, warning: true).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            AppLog.Info($"event=custom-action error source={context.Source} type={ex.GetType().Name} {ActionLogFields.CommandSummary(command)}");
            await ShowActionBalloonAsync(Loc.T("自定义动作"), Loc.T("自定义动作执行失败：内部错误"), warning: true).ConfigureAwait(false);
        }
    }

    private async Task RunImageHostAutoAsync(ActionImageContext context)
    {
        try
        {
            byte[] png = await EncodeActionPngAsync(context).ConfigureAwait(false);
            string fileName = ImageHostRequest.BuildUploadFileName(
                DateTime.Now,
                context.FileType,
                context.Settings.FileNameTemplate,
                context.Image.PixelWidth,
                context.Image.PixelHeight,
                ActionPaths.NextSequence());
            await UploadImageToImageHostAsync(
                context.Settings,
                png,
                fileName,
                context.FileType,
                context.Image.PixelWidth,
                context.Image.PixelHeight,
                context.Source).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            AppLog.Info($"event=image-host error source={context.Source} stage=prepare type={ex.GetType().Name}");
            await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("图床上传失败：准备图像失败"), warning: true).ConfigureAwait(false);
        }
    }

    /// <summary>历史面板「上传到图床」回调：上传该条目 PNG（需已启用图床且上传地址有效）。</summary>
    private void OnHistoryUploadRequested(HistoryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        AppSettings settings = _settings;
        if (!settings.ImageHostEnabled || !ImageHostRules.TryNormalizeUrl(settings.ImageHostUrl, out string normalizedUrl, out _) || normalizedUrl.Length == 0)
        {
            AppLog.Info("event=image-host skipped source=history reason=disabled");
            _tray?.ShowBalloon(Loc.T("图床上传"), Loc.T("图床上传未启用或上传地址无效，请先在 设置 → 功能开关 中配置。"), warning: true);
            return;
        }

        _historyStore ??= new ScreenshotHistoryStore(GetHistoryDirectoryPath());
        if (!_historyStore.TryGetPngPath(entry, out string path) || !File.Exists(path))
        {
            AppLog.Info($"event=image-host skipped source=history reason=file-missing id={entry.Id}");
            _tray?.ShowBalloon(Loc.T("图床上传"), Loc.T("历史文件不存在或已被移动。"), warning: true);
            return;
        }

        CaptureFileType fileType = entry.Source switch
        {
            HistorySource.LongCapture => CaptureFileType.LongScreenshot,
            HistorySource.Pin => CaptureFileType.Pin,
            _ => CaptureFileType.Screenshot,
        };
        AppLog.Info($"event=image-host manual source=history id={entry.Id} type={CaptureNaming.GetTypeLabel(fileType)} w={entry.Width} h={entry.Height} {ActionLogFields.UrlSummary(settings.ImageHostUrl)} {ActionLogFields.HeadersSummary(settings.ImageHostHeaders)}");
        _ = Task.Run(async () =>
        {
            try
            {
                byte[] png = await File.ReadAllBytesAsync(path).ConfigureAwait(false);
                string fileName = ImageHostRequest.BuildUploadFileName(
                    entry.Timestamp.ToLocalTime().DateTime,
                    fileType,
                    settings.FileNameTemplate,
                    entry.Width,
                    entry.Height,
                    ActionPaths.NextSequence());
                await UploadImageToImageHostAsync(settings, png, fileName, fileType, entry.Width, entry.Height, "history").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                AppLog.Info($"event=image-host error source=history stage=read type={ex.GetType().Name}");
                await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("图床上传失败：读取历史文件失败"), warning: true).ConfigureAwait(false);
            }
        });
    }

    private async Task UploadImageToImageHostAsync(
        AppSettings settings,
        byte[] pngBytes,
        string fileName,
        CaptureFileType fileType,
        int width,
        int height,
        string source)
    {
        if (!ImageHostHeaders.TryParse(settings.ImageHostHeaders, out IReadOnlyList<ImageHostHeader> headers, out _))
        {
            AppLog.Info($"event=image-host failed source={source} reason=invalid-headers {ActionLogFields.HeadersSummary(settings.ImageHostHeaders)}");
            await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("图床上传失败：请求头配置无效"), warning: true).ConfigureAwait(false);
            return;
        }

        if (!ImageHostRules.TryNormalizeUrl(settings.ImageHostUrl, out string url, out _) || url.Length == 0)
        {
            AppLog.Info($"event=image-host failed source={source} reason=invalid-url {ActionLogFields.UrlSummary(settings.ImageHostUrl)}");
            await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("图床上传失败：上传地址无效"), warning: true).ConfigureAwait(false);
            return;
        }

        string fieldName = ImageHostRules.TryNormalizeFieldName(settings.ImageHostField, out string normalizedField, out _)
            ? normalizedField
            : ImageHostRules.DefaultFieldName;
        string boundary = ImageHostRequest.CreateBoundary();
        ImageHostMultipart multipart = ImageHostRequest.BuildMultipart(fieldName, fileName, pngBytes, boundary);
        var stopwatch = Stopwatch.StartNew();
        AppLog.Info($"event=image-host start source={source} type={CaptureNaming.GetTypeLabel(fileType)} field={fieldName} file_chars={fileName.Length} bytes={pngBytes.Length} w={width} h={height} {ActionLogFields.UrlSummary(url)} {ActionLogFields.HeadersSummary(settings.ImageHostHeaders)} link_path={(string.IsNullOrEmpty(settings.ImageHostLinkPath) ? "<body>" : settings.ImageHostLinkPath)}");
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            var content = new ByteArrayContent(multipart.Body);
            content.Headers.TryAddWithoutValidation("Content-Type", multipart.ContentType);
            request.Content = content;
            foreach (ImageHostHeader header in headers)
            {
                if (string.Equals(header.Name, "Content-Type", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(header.Name, "Content-Length", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!request.Headers.TryAddWithoutValidation(header.Name, header.Value))
                {
                    content.Headers.TryAddWithoutValidation(header.Name, header.Value);
                }
            }

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(ActionTimeouts.DefaultTimeoutSeconds));
            using HttpResponseMessage response = await ActionImageHostHttpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, cts.Token).ConfigureAwait(false);
            int status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode)
            {
                AppLog.Info($"event=image-host failed source={source} reason=http-status status={status} elapsed_ms={stopwatch.ElapsedMilliseconds} bytes={pngBytes.Length}");
                await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.F($"图床上传失败：HTTP {status}"), warning: true).ConfigureAwait(false);
                return;
            }

            string body = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
            ImageHostLinkResult link = ImageHostResponse.ExtractLink(body, settings.ImageHostLinkPath);
            if (!link.Success)
            {
                AppLog.Info($"event=image-host failed source={source} reason=empty-response status={status} elapsed_ms={stopwatch.ElapsedMilliseconds} response_chars={body.Length} bytes={pngBytes.Length}");
                await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("图床上传失败：响应为空"), warning: true).ConfigureAwait(false);
                return;
            }

            bool copied = await TryCopyTextToClipboardAsync(link.Link).ConfigureAwait(false);
            AppLog.Info($"event=image-host done source={source} status={status} elapsed_ms={stopwatch.ElapsedMilliseconds} bytes={pngBytes.Length} response_chars={body.Length} link_chars={link.Link.Length} link_source={(link.ExtractedFromPath ? "path" : "body")} clipboard_copied={copied}");
            if (copied)
            {
                await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("已上传，链接已复制"), warning: false).ConfigureAwait(false);
            }
            else
            {
                await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("已上传，但链接写入剪贴板失败"), warning: true).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            AppLog.Info($"event=image-host failed source={source} reason=timeout elapsed_ms={stopwatch.ElapsedMilliseconds} bytes={pngBytes.Length}");
            await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.F($"图床上传失败：请求超时（{ActionTimeouts.DefaultTimeoutSeconds} 秒）"), warning: true).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            int statusCode = ex.StatusCode is null ? 0 : (int)ex.StatusCode.Value;
            AppLog.Info($"event=image-host failed source={source} reason=network status={statusCode} elapsed_ms={stopwatch.ElapsedMilliseconds} error_type={ex.GetType().Name}");
            await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("图床上传失败：网络错误"), warning: true).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            AppLog.Info($"event=image-host failed source={source} reason=internal error_type={ex.GetType().Name} elapsed_ms={stopwatch.ElapsedMilliseconds}");
            await ShowActionBalloonAsync(Loc.T("图床上传"), Loc.T("图床上传失败：内部错误"), warning: true).ConfigureAwait(false);
        }
    }
}
