using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using XhaiScreenCapture.App.Diagnostics;
using XhaiScreenCapture.Core.Branding;
using XhaiScreenCapture.Core.Upgrade;

namespace XhaiScreenCapture.App.Update;

/// <summary>v0.23 下载进度（字节；TotalBytes 可能未知）。</summary>
internal sealed record UpdateDownloadProgress(long BytesReceived, long? TotalBytes)
{
    public double? Fraction => TotalBytes is long total && total > 0
        ? Math.Clamp(BytesReceived / (double)total, 0.0, 1.0)
        : null;
}

/// <summary>更新检查/下载/校验失败（消息可直接用于气泡/对话框）。</summary>
internal sealed class UpdateOperationException : Exception
{
    public UpdateOperationException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}

/// <summary>下载完成但大小/SHA-256 校验失败（绝不运行安装包）。</summary>
internal sealed class UpdateVerificationException : Exception
{
    public UpdateVerificationException(string message) : base(message)
    {
    }
}

/// <summary>
/// v0.23 在线更新网络服务：拉取/解析 latest.json、流式下载更新包（连接/读取约 30 秒超时、可取消）、
/// 下载后强制校验文件大小（若清单有 size）与 SHA-256（64 位 hex，大小写不敏感）；失败/取消删除临时文件。
/// </summary>
internal sealed class UpdateService : IDisposable
{
    public const int TimeoutSeconds = 30;
    public const long MaxManifestBytes = 512 * 1024;
    public const long MaxDownloadBytes = 600L * 1024 * 1024;
    private const int BufferSize = 81920;

    private readonly SocketsHttpHandler _handler;
    private readonly HttpClient _http;

    public UpdateService()
    {
        _handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(TimeoutSeconds),
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            AllowAutoRedirect = true,
        };
        _http = new HttpClient(_handler, disposeHandler: false)
        {
            Timeout = Timeout.InfiniteTimeSpan,
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("XhaiScreenCapture/" + AppBrand.Version);
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
    }

    /// <summary>拉取并解析更新清单（总超时约 30 秒；失败抛出 UpdateOperationException；用户取消抛出 OperationCanceledException）。</summary>
    public async Task<UpdateManifest> FetchManifestAsync(string feedUrl, CancellationToken cancellationToken)
    {
        if (!UpdateFeedRules.TryNormalizeFeedUrl(feedUrl, out string normalized, out string? feedError) || normalized.Length == 0)
        {
            throw new UpdateOperationException("更新源地址无效：" + (feedError ?? "为空"));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, normalized);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true, NoStore = true };
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new UpdateOperationException($"检查更新超时（{TimeoutSeconds} 秒）");
        }
        catch (HttpRequestException ex)
        {
            throw new UpdateOperationException("网络请求失败：" + ex.Message, ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new UpdateOperationException($"服务器返回 HTTP {(int)response.StatusCode}");
            }

            if (response.Content.Headers.ContentLength is long length && length > MaxManifestBytes)
            {
                throw new UpdateOperationException("更新清单过大");
            }

            try
            {
                await using Stream stream = await response.Content.ReadAsStreamAsync(timeoutCts.Token).ConfigureAwait(false);
                using var buffer = new MemoryStream();
                byte[] chunk = new byte[8192];
                while (true)
                {
                    int read = await stream.ReadAsync(chunk.AsMemory(), timeoutCts.Token).ConfigureAwait(false);
                    if (read <= 0)
                    {
                        break;
                    }

                    if (buffer.Length + read > MaxManifestBytes)
                    {
                        throw new UpdateOperationException("更新清单过大");
                    }

                    buffer.Write(chunk, 0, read);
                }

                string text = Encoding.UTF8.GetString(buffer.ToArray());
                if (!UpdateManifestParser.TryParse(text, out UpdateManifest? manifest, out string parseError) || manifest is null)
                {
                    throw new UpdateOperationException("更新清单无效：" + parseError);
                }

                return manifest;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new UpdateOperationException($"读取更新清单超时（{TimeoutSeconds} 秒）");
            }
        }
    }

    /// <summary>
    /// 流式下载更新包到 updateDirectory，完成后校验大小与 SHA-256，通过后返回最终文件路径。
    /// 校验失败抛出 UpdateVerificationException；取消/网络/超时失败抛出 OperationCanceledException/UpdateOperationException；
    /// 任何失败都会删除临时文件（.part）。
    /// </summary>
    public async Task<string> DownloadVerifiedAsync(
        UpdateManifest manifest,
        string updateDirectory,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (!UpdateFeedRules.TryNormalizeHttpUrl(manifest.Url, out string url, out string? urlError))
        {
            throw new UpdateOperationException("更新包地址无效：" + (urlError ?? "仅支持 http/https"));
        }

        if (!UpdateVerifier.IsValidSha256Hex(manifest.Sha256))
        {
            throw new UpdateVerificationException("更新包校验失败：清单缺少有效的 SHA-256");
        }

        Directory.CreateDirectory(updateDirectory);
        string fileName = BuildInstallerFileName(manifest);
        string finalPath = Path.Combine(updateDirectory, fileName);
        string partPath = finalPath + ".part";
        TryDelete(partPath);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var headerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            headerCts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
            HttpResponseMessage response;
            try
            {
                response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, headerCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new UpdateOperationException($"连接更新服务器超时（{TimeoutSeconds} 秒）");
            }
            catch (HttpRequestException ex)
            {
                throw new UpdateOperationException("下载请求失败：" + ex.Message, ex);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new UpdateOperationException($"下载失败：服务器返回 HTTP {(int)response.StatusCode}");
                }

                long? total = manifest.Size ?? response.Content.Headers.ContentLength;
                if (total is long knownTotal && knownTotal > MaxDownloadBytes)
                {
                    throw new UpdateOperationException("更新包过大，已中止下载");
                }

                await using Stream input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                await using (var output = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
                {
                    byte[] buffer = new byte[BufferSize];
                    long received = 0;
                    progress?.Report(new UpdateDownloadProgress(0, total));
                    while (true)
                    {
                        using var readCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                        readCts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
                        int read;
                        try
                        {
                            read = await input.ReadAsync(buffer.AsMemory(), readCts.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                        {
                            throw new UpdateOperationException($"下载超时（{TimeoutSeconds} 秒未收到数据）");
                        }

                        if (read <= 0)
                        {
                            break;
                        }

                        await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                        received += read;
                        if (received > MaxDownloadBytes)
                        {
                            throw new UpdateOperationException("更新包过大，已中止下载");
                        }

                        progress?.Report(new UpdateDownloadProgress(received, total));
                    }

                    await output.FlushAsync(cancellationToken).ConfigureAwait(false);
                }
            }

            if (!UpdateVerifier.VerifyFile(partPath, manifest.Size, manifest.Sha256, out string verifyError))
            {
                throw new UpdateVerificationException("更新包校验失败：" + verifyError);
            }

            if (File.Exists(finalPath))
            {
                File.Delete(finalPath);
            }

            File.Move(partPath, finalPath, overwrite: false);
            AppLog.Info($"update download verified path=\"{finalPath}\" size={new FileInfo(finalPath).Length}");
            return finalPath;
        }
        catch (UpdateVerificationException)
        {
            TryDelete(partPath);
            throw;
        }
        catch
        {
            TryDelete(partPath);
            throw;
        }
    }

    internal static string BuildInstallerFileName(UpdateManifest manifest)
    {
        string name = string.Empty;
        if (Uri.TryCreate(manifest.Url, UriKind.Absolute, out Uri? uri))
        {
            name = Path.GetFileName(uri.AbsolutePath);
        }

        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new StringBuilder();
        foreach (char c in name)
        {
            cleaned.Append(invalid.Contains(c) || char.IsControl(c) ? '_' : c);
        }

        string candidate = cleaned.ToString().Trim().TrimEnd('.');
        if (candidate.Length == 0 || candidate.Length > 120)
        {
            candidate = "XhaiScreenCapture-Setup-" + manifest.Version + ".exe";
        }

        return candidate;
    }

    public static void TryDelete(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // ignore cleanup failure
        }
    }

    public void Dispose()
    {
        _http.Dispose();
        _handler.Dispose();
    }
}
