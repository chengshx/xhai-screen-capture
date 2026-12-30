using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.App.Storage;
using XhaiScreenCapture.App.Ui;
using XhaiScreenCapture.App.Update;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Settings;
using XhaiScreenCapture.Core.Ui;
using XhaiScreenCapture.Core.Upgrade;

namespace XhaiScreenCapture;

/// <summary>v0.23 在线自动更新（GitHub Releases latest.json）：自动/手动检查、更新对话框、下载校验、静默安装后重启。</summary>
public partial class XhaiApp
{
    private static readonly TimeSpan AutoUpdateInitialDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan AutoUpdateInterval = TimeSpan.FromHours(24);
    private static readonly TimeSpan AutoUpdateBusyRetry = TimeSpan.FromMinutes(5);

    private UpdateService? _updateService;
    private DispatcherTimer? _updateAutoTimer;
    private CancellationTokenSource? _updateCheckCts;
    private CancellationTokenSource? _updateDownloadCts;
    private bool _updateCheckRunning;
    private bool _updateDownloadRunning;
    private bool _updateDialogOpen;
    private bool _updateProgressDialogOpen;
    private bool _afterUpdateRequested;
    private string _afterUpdateExpected = string.Empty;
    private bool _afterUpdateFailedRequested;
    private string _afterUpdateFailedInstaller = string.Empty;

    private void CaptureUpdateLaunchArgs(IReadOnlyList<string> args)
    {
        if (UpdateLaunchArgs.TryParseAfterUpdateFailed(args, out string? failedInstaller) && !string.IsNullOrWhiteSpace(failedInstaller))
        {
            _afterUpdateFailedRequested = true;
            _afterUpdateFailedInstaller = failedInstaller!;
        }

        if (UpdateLaunchArgs.TryParseAfterUpdate(args, out string? expectedVersion))
        {
            _afterUpdateRequested = true;
            _afterUpdateExpected = expectedVersion ?? string.Empty;
        }

        if (_afterUpdateRequested || _afterUpdateFailedRequested)
        {
            AppLog.Info($"update launch-args afterUpdate={_afterUpdateRequested} expected=\"{(string.IsNullOrEmpty(_afterUpdateExpected) ? "<unspecified>" : _afterUpdateExpected)}\" afterUpdateFailed={_afterUpdateFailedRequested} installer=\"{_afterUpdateFailedInstaller}\"");
        }
    }

    /// <summary>App 启动完成（托盘/热键/设置就绪）后调用：显示 --after-update 一次性气泡并安排自动更新检查。</summary>
    internal void InitializeUpdateFeature()
    {
        ShowPostUpdateNotificationIfNeeded();
        ApplyAutoUpdateTimerForSettings(previousEnabled: null, trigger: "startup");
    }

    private void ShowPostUpdateNotificationIfNeeded()
    {
        if (_tray is null)
        {
            return;
        }

        if (_afterUpdateFailedRequested)
        {
            string installer = _afterUpdateFailedInstaller;
            AppLog.Info($"event=after-update-failed installer=\"{installer}\"");
            string message = Loc.F($"更新未完成，请手动运行已下载的安装包：{installer}");
            _tray.ShowBalloon(Loc.T("更新未完成"), message, warning: true);
            return;
        }

        if (!_afterUpdateRequested)
        {
            return;
        }

        bool matches = string.IsNullOrEmpty(_afterUpdateExpected)
            || (AppVersionComparer.TryParse(_afterUpdateExpected, out Version expected)
                && AppVersionComparer.TryParse(AppBrand.Version, out Version current)
                && expected.CompareTo(current) == 0);
        AppLog.Info($"event=after-update version={AppBrand.Version} expected=\"{(string.IsNullOrEmpty(_afterUpdateExpected) ? "<unspecified>" : _afterUpdateExpected)}\" matches={matches}");
        if (matches)
        {
            _tray.ShowBalloon(Loc.T("更新完成"), Loc.F($"已更新到 {AppBrand.Version}"), warning: false);
        }
        else
        {
            AppLog.Info("event=after-update notification-skipped reason=version-mismatch");
        }
    }

    /// <summary>设置保存（或启动）后同步自动检查定时器：关闭→停止；开启且之前关闭→30 秒后检查；保持开启→保留现有计划。</summary>
    internal void OnUpdateSettingsApplied(bool previousAutoUpdateCheck, string trigger)
    {
        ApplyAutoUpdateTimerForSettings(previousAutoUpdateCheck, trigger);
    }

    private void ApplyAutoUpdateTimerForSettings(bool? previousEnabled, string trigger)
    {
        if (_exiting)
        {
            return;
        }

        if (!_settings.AutoUpdateCheck)
        {
            if (_updateAutoTimer is not null)
            {
                StopAutoUpdateTimer();
            }

            AppLog.Info($"update auto-check disabled trigger={trigger}");
            return;
        }

        if (previousEnabled == true && _updateAutoTimer is not null)
        {
            AppLog.Info($"update auto-check kept trigger={trigger} interval_s={_updateAutoTimer.Interval.TotalSeconds:0}");
            return;
        }

        ScheduleAutoUpdateCheck(AutoUpdateInitialDelay, trigger);
    }

    private void ScheduleAutoUpdateCheck(TimeSpan delay, string reason)
    {
        StopAutoUpdateTimer();
        if (_exiting)
        {
            return;
        }

        var timer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = delay <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(1) : delay,
        };
        timer.Tick += OnAutoUpdateTimerTick;
        _updateAutoTimer = timer;
        timer.Start();
        AppLog.Info($"update auto-check scheduled delay_s={timer.Interval.TotalSeconds:0} reason={reason}");
    }

    private void OnAutoUpdateTimerTick(object? sender, EventArgs e)
    {
        StopAutoUpdateTimer();
        _ = RunAutoUpdateCheckAsync();
    }

    private void StopAutoUpdateTimer()
    {
        if (_updateAutoTimer is null)
        {
            return;
        }

        try
        {
            _updateAutoTimer.Stop();
            _updateAutoTimer.Tick -= OnAutoUpdateTimerTick;
        }
        catch (Exception ex)
        {
            AppLog.Error("update auto-check timer stop failed", ex);
        }

        _updateAutoTimer = null;
    }

    private async Task RunAutoUpdateCheckAsync()
    {
        if (_exiting)
        {
            return;
        }

        if (!_settings.AutoUpdateCheck)
        {
            AppLog.Info("update auto-check skipped reason=disabled");
            return;
        }

        if (_updateCheckRunning)
        {
            AppLog.Info("update auto-check skipped reason=check-running retry_s=300");
            ScheduleAutoUpdateCheck(AutoUpdateBusyRetry, "check-running-retry");
            return;
        }

        if (IsUpdateBusyForAutoCheck())
        {
            AppLog.Info($"update auto-check skipped reason=busy retry_s={(int)AutoUpdateBusyRetry.TotalSeconds} session={_session is not null} gif={_gifRecorder is not null} countdown={_countdown is not null} settings={_settingsWindow is not null} history={_historyWindow is not null} fullscreen={_fullscreenCaptureBusy} dialog={_updateDialogOpen || _updateProgressDialogOpen}");
            ScheduleAutoUpdateCheck(AutoUpdateBusyRetry, "busy-retry");
            return;
        }

        AppLog.Info("update auto-check start");
        try
        {
            await RunUpdateCheckAsync(manual: false, feedOverride: null, trigger: "auto");
        }
        catch (Exception ex)
        {
            AppLog.Error("update auto-check unexpected failed", ex);
        }

        if (!_exiting && _settings.AutoUpdateCheck)
        {
            ScheduleAutoUpdateCheck(AutoUpdateInterval, "interval");
        }
    }

    private bool IsUpdateBusyForAutoCheck() =>
        _session is not null
        || _gifRecorder is { IsActive: true }
        || _countdown is not null
        || _fullscreenCaptureBusy
        || _settingsWindow is not null
        || _historyWindow is not null
        || _updateDialogOpen
        || _updateProgressDialogOpen
        || _updateDownloadRunning;

    /// <summary>手动检查（托盘「检查更新…」）：无论自动开关是否开启都会检查；失败/无新版给提示。</summary>
    private Task CheckForUpdatesFromTrayAsync() => RunUpdateCheckAsync(manual: true, feedOverride: null, trigger: "tray");

    /// <summary>设置页「立即检查更新」回调：使用设置页当前（可能尚未保存）的有效更新源地址。</summary>
    internal Task CheckForUpdatesFromSettingsAsync(string effectiveFeedUrl) =>
        RunUpdateCheckAsync(manual: true, feedOverride: effectiveFeedUrl, trigger: "settings");

    private Window? OwnerWindowForUpdateDialogs() =>
        _settingsWindow is { IsVisible: true } ? _settingsWindow : null;

    private async Task RunUpdateCheckAsync(bool manual, string? feedOverride, string trigger)
    {
        if (_updateCheckRunning)
        {
            AppLog.Info($"update check ignored trigger={trigger} manual={manual} reason=already-running");
            if (manual)
            {
                AppDialog.Show(Loc.T("正在检查更新，请稍候完成后再试。"), Loc.T("检查更新"), AppDialogKind.Info, OwnerWindowForUpdateDialogs());
            }

            return;
        }

        _updateCheckRunning = true;
        var cts = new CancellationTokenSource();
        _updateCheckCts = cts;
        string feed = UpdateFeedRules.ResolveFeedUrl(feedOverride ?? _settings.UpdateFeedUrl);
        AppLog.Info($"update check start trigger={trigger} manual={manual} feed=\"{feed}\" current={AppBrand.Version}");
        string? statusMessage = null;
        try
        {
            _updateService ??= new UpdateService();
            UpdateManifest manifest;
            try
            {
                manifest = await _updateService.FetchManifestAsync(feed, cts.Token);
            }
            catch (OperationCanceledException)
            {
                AppLog.Info($"update check canceled trigger={trigger}");
                statusMessage = Loc.T("已取消检查更新");
                return;
            }
            catch (UpdateOperationException ex)
            {
                statusMessage = HandleUpdateCheckFailure(manual, trigger, ex.Message);
                return;
            }
            catch (Exception ex)
            {
                statusMessage = HandleUpdateCheckFailure(manual, trigger, ex.Message);
                return;
            }

            string nowUtc = FormatUtcNow();
            UpdateAvailability availability = UpdateVersionRules.Evaluate(manifest, AppBrand.Version, _settings.UpdateSkippedVersion);
            AppLog.Info($"update check result trigger={trigger} status={availability.ToString().ToLowerInvariant()} current={AppBrand.Version} latest={manifest.Version} skipped=\"{(string.IsNullOrEmpty(_settings.UpdateSkippedVersion) ? "<none>" : _settings.UpdateSkippedVersion)}\" force={manifest.Force} minVersion=\"{(string.IsNullOrEmpty(manifest.MinVersion) ? "<none>" : manifest.MinVersion)}\" size={(manifest.Size?.ToString(CultureInfo.InvariantCulture) ?? "<none>")}");
            PersistUpdateMetadata(lastUpdateCheck: nowUtc, skippedVersion: null);

            switch (availability)
            {
                case UpdateAvailability.UpToDate:
                    statusMessage = Loc.T("当前已是最新版本");
                    if (manual)
                    {
                        AppDialog.Show(
                            Loc.F($"当前已是最新版本（v{AppBrand.Version}）。"),
                            Loc.T("检查更新"),
                            AppDialogKind.Info,
                            OwnerWindowForUpdateDialogs());
                    }

                    break;

                case UpdateAvailability.Skipped:
                    statusMessage = Loc.F($"已跳过版本 {manifest.Version}");
                    if (manual)
                    {
                        AppDialog.Show(
                            Loc.F($"已跳过版本 {manifest.Version}，不再提示该版本；当前版本 v{AppBrand.Version}。"),
                            Loc.T("检查更新"),
                            AppDialogKind.Info,
                            OwnerWindowForUpdateDialogs());
                    }

                    break;

                case UpdateAvailability.Available:
                    statusMessage = Loc.F($"发现新版本 {manifest.Version}");
                    RefreshUpdateWindow(statusMessage);
                    UpdateDialogChoice choice = ShowUpdateAvailableDialog(manifest, trigger);
                    switch (choice)
                    {
                        case UpdateDialogChoice.UpdateNow:
                            if (AppPaths.IsPortable)
                            {
                                HandlePortableUpdate(manifest, trigger);
                                statusMessage = Loc.F($"便携版请手动下载新版 zip（{manifest.Version}）");
                            }
                            else
                            {
                                await DownloadAndApplyUpdateAsync(manifest, trigger);
                                return;
                            }

                            break;

                        case UpdateDialogChoice.Skip:
                            PersistUpdateMetadata(lastUpdateCheck: null, skippedVersion: manifest.Version);
                            statusMessage = Loc.F($"已跳过版本 {manifest.Version}");
                            AppLog.Info($"update skipped version={manifest.Version} trigger={trigger}");
                            break;

                        case UpdateDialogChoice.Later:
                            statusMessage = Loc.F($"发现新版本 {manifest.Version}（已稍后提醒）");
                            AppLog.Info($"update deferred version={manifest.Version} trigger={trigger}");
                            break;

                        case UpdateDialogChoice.Exit:
                            AppLog.Info($"update exit-forced version={manifest.Version} trigger={trigger}");
                            RefreshUpdateWindow(Loc.F($"发现新版本 {manifest.Version}（强制更新）"));
                            ExitApplication();
                            return;
                    }

                    break;
            }
        }
        catch (Exception ex)
        {
            AppLog.Error($"update check unexpected failed trigger={trigger}", ex);
            statusMessage = Loc.F($"检查失败：{LocalizeUpdateFailureDetail(ex.Message)}");
            if (manual)
            {
                AppDialog.Show(Loc.F($"检查更新失败：{LocalizeUpdateFailureDetail(ex.Message)}"), Loc.T("检查更新失败"), AppDialogKind.Error, OwnerWindowForUpdateDialogs());
            }
        }
        finally
        {
            if (ReferenceEquals(_updateCheckCts, cts))
            {
                _updateCheckCts = null;
            }

            cts.Dispose();
            _updateCheckRunning = false;
            RefreshUpdateWindow(statusMessage);
        }
    }

    private string HandleUpdateCheckFailure(bool manual, string trigger, string detail)
    {
        AppLog.Info($"update check failed trigger={trigger} manual={manual} error=\"{detail}\"");
        PersistUpdateMetadata(lastUpdateCheck: FormatUtcNow(), skippedVersion: null);
        string localizedDetail = LocalizeUpdateFailureDetail(detail);
        string status = Loc.F($"检查失败：{localizedDetail}");
        RefreshUpdateWindow(status);
        if (manual)
        {
            AppDialog.Show(
                Loc.F($"检查更新失败：{localizedDetail}\n\n请检查网络连接或更新源地址后重试。"),
                Loc.T("检查更新失败"),
                AppDialogKind.Error,
                OwnerWindowForUpdateDialogs());
        }

        return status;
    }

    private static string FormatUtcNow() =>
        DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private void PersistUpdateMetadata(string? lastUpdateCheck, string? skippedVersion)
    {
        AppSettings updated = _settings with
        {
            LastUpdateCheck = lastUpdateCheck ?? _settings.LastUpdateCheck,
            UpdateSkippedVersion = skippedVersion ?? _settings.UpdateSkippedVersion,
        };
        _settings = updated;
        try
        {
            _settingsStore?.Save(updated);
            AppLog.Info($"update metadata saved lastUpdateCheck=\"{(string.IsNullOrEmpty(updated.LastUpdateCheck) ? "<never>" : updated.LastUpdateCheck)}\" skippedVersion=\"{(string.IsNullOrEmpty(updated.UpdateSkippedVersion) ? "<none>" : updated.UpdateSkippedVersion)}\"");
        }
        catch (Exception ex)
        {
            AppLog.Error("update metadata save failed", ex);
        }
    }

    private void RefreshUpdateWindow(string? statusMessage)
    {
        try
        {
            _settingsWindow?.RefreshUpdateState(_settings.LastUpdateCheck, _settings.UpdateSkippedVersion, statusMessage);
        }
        catch (Exception ex)
        {
            AppLog.Error("update settings-window refresh failed", ex);
        }
    }

    private UpdateDialogChoice ShowUpdateAvailableDialog(UpdateManifest manifest, string trigger)
    {
        _updateDialogOpen = true;
        try
        {
            AppLog.Info($"update dialog show trigger={trigger} version={manifest.Version} current={AppBrand.Version} force={manifest.Force} portable={AppPaths.IsPortable} size={(manifest.Size?.ToString(CultureInfo.InvariantCulture) ?? "<none>")}");
            UpdateDialogChoice choice = UpdateDialogs.ShowAvailable(OwnerWindowForUpdateDialogs(), manifest, AppBrand.Version, AppPaths.IsPortable);
            AppLog.Info($"update dialog result trigger={trigger} version={manifest.Version} choice={choice.ToString().ToLowerInvariant()}");
            return choice;
        }
        finally
        {
            _updateDialogOpen = false;
        }
    }

    private void HandlePortableUpdate(UpdateManifest manifest, string trigger)
    {
        bool openPage = UpdateDialogs.ShowPortablePrompt(OwnerWindowForUpdateDialogs(), manifest);
        AppLog.Info($"update portable prompt version={manifest.Version} trigger={trigger} open_page={openPage}");
        if (openPage)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = UpdateFeedRules.ReleasesPageUrl,
                    UseShellExecute = true,
                });
                AppLog.Info($"update release-page opened url=\"{UpdateFeedRules.ReleasesPageUrl}\"");
            }
            catch (Exception ex)
            {
                AppLog.Error("update open release page failed", ex);
                _tray?.ShowBalloon(Loc.T("便携版更新"), Loc.T("打开下载页面失败：") + ex.Message, warning: true);
            }
        }
    }

    private async Task DownloadAndApplyUpdateAsync(UpdateManifest manifest, string trigger)
    {
        if (_updateDownloadRunning)
        {
            AppLog.Info("update download ignored reason=already-running");
            return;
        }

        _updateDownloadRunning = true;
        var cts = new CancellationTokenSource();
        _updateDownloadCts = cts;
        string updateDirectory = AppPaths.UpdateDirectory;
        AppLog.Info($"update download start trigger={trigger} version={manifest.Version} dir=\"{updateDirectory}\" expected_size={(manifest.Size?.ToString(CultureInfo.InvariantCulture) ?? "<none>")} sha256={manifest.Sha256}");
        RefreshUpdateWindow(Loc.T("正在下载更新…"));
        try
        {
            UpdateService service = _updateService ??= new UpdateService();
            string? finalPath = null;
            Exception? failure = null;
            bool canceled = false;
            UpdateDownloadDialog dialog = new(manifest, OwnerWindowForUpdateDialogs());
            dialog.CancelRequested += () =>
            {
                AppLog.Info("update download cancel-requested");
                try
                {
                    cts.Cancel();
                }
                catch
                {
                    // ignore
                }
            };
            var progress = new Progress<UpdateDownloadProgress>(item =>
            {
                try
                {
                    dialog.UpdateProgress(item);
                }
                catch
                {
                    // ignore UI race after close
                }
            });
            dialog.Loaded += async (_, _) =>
            {
                try
                {
                    finalPath = await service.DownloadVerifiedAsync(manifest, updateDirectory, progress, cts.Token);
                }
                catch (OperationCanceledException)
                {
                    canceled = true;
                }
                catch (UpdateVerificationException ex)
                {
                    failure = ex;
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
                finally
                {
                    try
                    {
                        dialog.Finish();
                    }
                    catch
                    {
                        // ignore
                    }
                }
            };

            _updateProgressDialogOpen = true;
            dialog.ShowDialog();
            _updateProgressDialogOpen = false;

            if (canceled || cts.IsCancellationRequested)
            {
                AppLog.Info($"update download canceled version={manifest.Version}");
                UpdateService.TryDelete(finalPath);
                _tray?.ShowBalloon(Loc.T("更新"), Loc.T("已取消更新下载。"), warning: false);
                RefreshUpdateWindow(Loc.T("已取消更新下载"));
                return;
            }

            if (failure is UpdateVerificationException verificationException)
            {
                string detail = LocalizeVerifyFailure(verificationException.Message);
                AppLog.Info($"update verify failed version={manifest.Version} error=\"{verificationException.Message}\"");
                RefreshUpdateWindow(Loc.T("更新包校验失败"));
                _tray?.ShowBalloon(Loc.T("更新包校验失败"), Loc.T("更新包校验失败，已删除下载的临时文件。"), warning: true);
                AppDialog.Show(
                    Loc.F($"下载的更新包未通过完整性校验（{detail}），已删除临时文件，更新已中止。\n\n请稍后重试，或手动下载安装：{manifest.Url}"),
                    Loc.T("更新包校验失败"),
                    AppDialogKind.Error,
                    OwnerWindowForUpdateDialogs());
                return;
            }

            if (failure is not null || string.IsNullOrEmpty(finalPath))
            {
                string detail = failure?.Message ?? Loc.T("未知错误");
                string localizedDetail = LocalizeUpdateFailureDetail(detail);
                AppLog.Info($"update download failed version={manifest.Version} error=\"{detail}\"");
                RefreshUpdateWindow(Loc.T("下载更新失败"));
                _tray?.ShowBalloon(Loc.T("下载更新失败"), Loc.T("下载更新失败，请稍后重试。"), warning: true);
                AppDialog.Show(
                    Loc.F($"下载更新失败：{localizedDetail}\n\n请检查网络后重试，或手动下载安装：{manifest.Url}"),
                    Loc.T("下载更新失败"),
                    AppDialogKind.Error,
                    OwnerWindowForUpdateDialogs());
                return;
            }

            long actualSize = 0;
            try
            {
                actualSize = new FileInfo(finalPath).Length;
            }
            catch
            {
                // ignore
            }

            AppLog.Info($"update download done path=\"{finalPath}\" size={actualSize} version={manifest.Version} sha256_ok=True size_ok=True");
            bool launched = LaunchUpdateInstaller(manifest, finalPath, out string launchError);
            if (!launched)
            {
                AppLog.Info($"update launch failed version={manifest.Version} error=\"{launchError}\" installer=\"{finalPath}\"");
                RefreshUpdateWindow(Loc.T("启动更新安装程序失败"));
                _tray?.ShowBalloon(Loc.T("启动更新安装程序失败"), Loc.T("请手动运行已下载的安装包。"), warning: true);
                AppDialog.Show(
                    Loc.F($"无法启动更新安装程序：{launchError}\n\n已下载的安装包位于：{finalPath}\n请手动运行该安装包完成更新。"),
                    Loc.T("启动更新安装程序失败"),
                    AppDialogKind.Error,
                    OwnerWindowForUpdateDialogs());
                return;
            }

            AppLog.Info($"update apply launch setup=\"{finalPath}\" version={manifest.Version} args=\"/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /AUTOUPDATE=1\"");
            RefreshUpdateWindow(Loc.F($"正在安装更新 {manifest.Version}…"));
            ExitApplication();
        }
        catch (Exception ex)
        {
            AppLog.Error("update download unexpected failed", ex);
            RefreshUpdateWindow(Loc.T("下载更新失败"));
            AppDialog.Show(
                Loc.F($"下载更新失败：{LocalizeUpdateFailureDetail(ex.Message)}"),
                Loc.T("下载更新失败"),
                AppDialogKind.Error,
                OwnerWindowForUpdateDialogs());
        }
        finally
        {
            _updateProgressDialogOpen = false;
            if (ReferenceEquals(_updateDownloadCts, cts))
            {
                _updateDownloadCts = null;
            }

            cts.Dispose();
            _updateDownloadRunning = false;
        }
    }

    private static readonly (string Prefix, string English)[] UpdateErrorTranslations =
    {
        ("检查更新超时（30 秒）", "Update check timed out (30 seconds)"),
        ("读取更新清单超时（30 秒）", "Reading the update manifest timed out (30 seconds)"),
        ("连接更新服务器超时（30 秒）", "Connecting to the update server timed out (30 seconds)"),
        ("下载超时（30 秒未收到数据）", "Download timed out (no data received for 30 seconds)"),
        ("更新清单过大", "Update manifest is too large"),
        ("更新包过大，已中止下载", "Update package is too large; download aborted"),
        ("更新清单为空", "Update manifest is empty"),
        ("更新清单根节点不是对象", "Update manifest root is not an object"),
        ("检查更新超时", "Update check timed out"),
        ("服务器返回 HTTP ", "Server returned HTTP "),
        ("下载失败：服务器返回 HTTP ", "Download failed: server returned HTTP "),
        ("网络请求失败：", "Network request failed: "),
        ("下载请求失败：", "Download request failed: "),
        ("更新清单无效：", "Invalid update manifest: "),
        ("更新源地址无效：", "Invalid update feed URL: "),
        ("更新包地址无效：", "Invalid update package URL: "),
        ("更新清单 JSON 无效：", "Invalid update manifest JSON: "),
    };

    /// <summary>英文模式下尽量把更新服务/解析器的中文错误细节映射为英文；未命中时保留原文。</summary>
    private static string LocalizeUpdateFailureDetail(string detail)
    {
        if (!Loc.IsEnglish || string.IsNullOrEmpty(detail))
        {
            return detail;
        }

        foreach ((string prefix, string english) in UpdateErrorTranslations)
        {
            if (detail.StartsWith(prefix, StringComparison.Ordinal))
            {
                return english + LocalizeUpdateFailureDetail(detail[prefix.Length..]);
            }
        }

        return detail;
    }

    private static string LocalizeVerifyFailure(string message)
    {
        string detail = message.StartsWith("更新包校验失败：", StringComparison.Ordinal)
            ? message["更新包校验失败：".Length..]
            : message;
        if (detail.Contains("SHA-256 不一致", StringComparison.Ordinal))
        {
            return Loc.T("SHA-256 校验不一致");
        }

        if (detail.Contains("大小不一致", StringComparison.Ordinal))
        {
            return Loc.T("文件大小不一致");
        }

        if (detail.Contains("缺少有效", StringComparison.Ordinal))
        {
            return Loc.T("清单缺少有效的 SHA-256");
        }

        return Loc.T("文件校验失败");
    }

    /// <summary>启动隐藏的 PowerShell 包装进程：等待静默安装包退出，成功→新版本 exe --after-update=版本；失败→--after-update-failed=安装包路径。</summary>
    private bool LaunchUpdateInstaller(UpdateManifest manifest, string setupPath, out string error)
    {
        error = string.Empty;
        try
        {
            if (!File.Exists(setupPath))
            {
                error = Loc.T("安装包文件不存在");
                return false;
            }

            string exePath = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "XhaiScreenCapture.exe");
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            {
                error = Loc.T("无法确定当前程序路径");
                return false;
            }

            string updateDirectory = Path.GetDirectoryName(setupPath) ?? AppPaths.UpdateDirectory;
            string logPath = Path.Combine(updateDirectory, "apply-update.log");
            string powershell = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");
            if (!File.Exists(powershell))
            {
                powershell = "powershell.exe";
            }

            const string wrapperScript = """
$ErrorActionPreference = 'Stop'
function Write-UpdateLog([string]$message) {
  try { Add-Content -LiteralPath $env:XHAI_UPDATE_LOG -Value ((Get-Date).ToString('o') + ' ' + $message) -Encoding UTF8 } catch { }
}
Write-UpdateLog ('wrapper-start setup=' + $env:XHAI_UPDATE_SETUP + ' exe=' + $env:XHAI_UPDATE_EXE + ' version=' + $env:XHAI_UPDATE_VERSION)
try {
  $process = Start-Process -FilePath $env:XHAI_UPDATE_SETUP -ArgumentList @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/AUTOUPDATE=1') -PassThru -Wait
  Write-UpdateLog ('setup-exit code=' + $process.ExitCode)
  if ($process.ExitCode -eq 0) {
    Write-UpdateLog ('restart-after-update exe=' + $env:XHAI_UPDATE_EXE + ' version=' + $env:XHAI_UPDATE_VERSION)
    Start-Process -FilePath $env:XHAI_UPDATE_EXE -ArgumentList @('--after-update=' + $env:XHAI_UPDATE_VERSION) | Out-Null
  } else {
    Write-UpdateLog ('restart-after-failed exe=' + $env:XHAI_UPDATE_EXE)
    $failedArg = '--after-update-failed="' + $env:XHAI_UPDATE_SETUP + '"'
    Start-Process -FilePath $env:XHAI_UPDATE_EXE -ArgumentList $failedArg | Out-Null
  }
} catch {
  Write-UpdateLog ('error ' + $_.Exception.Message)
  try {
    $failedArg = '--after-update-failed="' + $env:XHAI_UPDATE_SETUP + '"'
    Start-Process -FilePath $env:XHAI_UPDATE_EXE -ArgumentList $failedArg | Out-Null
  } catch { }
}
""";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(wrapperScript));
            var startInfo = new ProcessStartInfo
            {
                FileName = powershell,
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + encoded,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = updateDirectory,
            };
            startInfo.EnvironmentVariables["XHAI_UPDATE_SETUP"] = setupPath;
            startInfo.EnvironmentVariables["XHAI_UPDATE_EXE"] = exePath;
            startInfo.EnvironmentVariables["XHAI_UPDATE_VERSION"] = manifest.Version;
            startInfo.EnvironmentVariables["XHAI_UPDATE_LOG"] = logPath;
            using Process? process = Process.Start(startInfo);
            if (process is null)
            {
                error = Loc.T("无法启动更新包装进程");
                return false;
            }

            AppLog.Info($"update wrapper started pid={process.Id} log=\"{logPath}\"");
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    internal void CancelUpdateOperations(string reason)
    {
        StopAutoUpdateTimer();
        try
        {
            if (_updateCheckCts is { IsCancellationRequested: false } checkCts)
            {
                AppLog.Info($"update check cancel-requested reason={reason}");
                checkCts.Cancel();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("cancel update check failed", ex);
        }

        try
        {
            if (_updateDownloadCts is { IsCancellationRequested: false } downloadCts)
            {
                AppLog.Info($"update download cancel-requested reason={reason}");
                downloadCts.Cancel();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("cancel update download failed", ex);
        }
    }

    internal void DisposeUpdateService()
    {
        try
        {
            _updateService?.Dispose();
        }
        catch
        {
            // ignore
        }

        _updateService = null;
    }
}
