using System.Text.Json;

namespace XhaiScreenCapture.Core.Upgrade;

/// <summary>latest.json 更新清单（v0.23）：version/url/sha256 必填，size/notes/minVersion/force/publishedAt 可选。</summary>
public sealed record UpdateManifest(
    string Version,
    string Url,
    string Sha256,
    long? Size,
    string Notes,
    string? MinVersion,
    bool Force,
    string? PublishedAt);
