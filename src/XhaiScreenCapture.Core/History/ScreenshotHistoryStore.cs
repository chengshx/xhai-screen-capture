using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace XhaiScreenCapture.Core.History;

/// <summary>
/// v0.15 截图历史存储：PNG 文件 + history.json 索引（默认最近 50 条）。
/// - 记录/列表（按时间倒序，同一时间按 Id 稳定排序）/删除/清空/禁用不新增；
/// - 超过上限自动淘汰最旧条目并删除其 PNG；
/// - 索引损坏/缺失/含无效条目时容错：忽略损坏条目，必要时扫描目录内 PNG 重建索引；
/// - 文件操作失败不抛到界面（由返回值 Error/Warnings 报告，调用方写日志不影响主流程）。
/// </summary>
public sealed class ScreenshotHistoryStore
{
    public const int DefaultMaxEntries = 50;
    public const int IndexVersion = 1;
    public const string IndexFileName = "history.json";

    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
    private static readonly string[] TimestampFormats =
    {
        "yyyyMMdd_HHmmss_fff",
        "yyyy-MM-dd'T'HH:mm:ss.fffffffK",
        "o",
    };

    public ScreenshotHistoryStore(string directory, int maxEntries = DefaultMaxEntries)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new ArgumentException("历史目录不能为空。", nameof(directory));
        }

        if (maxEntries < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxEntries), "历史保留条数至少为 1。");
        }

        DirectoryPath = Path.GetFullPath(directory);
        MaxEntries = maxEntries;
    }

    public string DirectoryPath { get; }

    public string IndexPath => Path.Combine(DirectoryPath, IndexFileName);

    public int MaxEntries { get; }

    /// <summary>读取历史列表；索引损坏/缺失/无效条目自动容错并按需重建。</summary>
    public HistoryLoadResult Load()
    {
        var warnings = new List<string>();
        if (!Directory.Exists(DirectoryPath))
        {
            return new HistoryLoadResult(Array.Empty<HistoryEntry>(), false, false, warnings);
        }

        bool indexExists = File.Exists(IndexPath);
        List<HistoryEntry>? parsed = null;
        bool corrupt = false;
        bool hadInvalidEntries = false;
        if (indexExists)
        {
            try
            {
                string json = File.ReadAllText(IndexPath, Encoding.UTF8);
                parsed = ParseIndex(json, warnings, out hadInvalidEntries);
                if (parsed is null)
                {
                    corrupt = true;
                    warnings.Add("history.json 格式损坏，已尝试从 PNG 文件重建索引");
                }
            }
            catch (Exception ex)
            {
                corrupt = true;
                warnings.Add($"读取 history.json 失败（{ex.Message}），已尝试从 PNG 文件重建索引");
            }
        }

        if (parsed is null)
        {
            // 索引缺失或损坏：扫描目录内 PNG 重建。
            List<HistoryEntry> rebuilt = RebuildFromFiles(warnings);
            bool rebuiltFlag = corrupt || rebuilt.Count > 0;
            if (rebuiltFlag)
            {
                try
                {
                    SaveIndex(rebuilt);
                }
                catch (Exception ex)
                {
                    warnings.Add($"重建 history.json 写入失败（{ex.Message}）");
                }
            }

            return new HistoryLoadResult(rebuilt, corrupt, rebuiltFlag, warnings);
        }

        var originalCount = parsed.Count;
        List<HistoryEntry> sorted = SortAndTrim(parsed, warnings, out bool trimmed);
        bool repairedNeeded = trimmed || hadInvalidEntries || sorted.Count != originalCount;
        if (repairedNeeded)
        {
            try
            {
                SaveIndex(sorted);
            }
            catch (Exception ex)
            {
                warnings.Add($"修复 history.json 写入失败（{ex.Message}）");
            }
        }

        return new HistoryLoadResult(sorted, false, false, warnings);
    }

    public IReadOnlyList<HistoryEntry> List() => Load().Entries;

    /// <summary>
    /// 写入一条历史：enabled=false 时不新增任何文件/索引；PNG 非法/IO 失败返回 Added=false + Error，不抛异常。
    /// 成功时自动淘汰超出 MaxEntries 的最旧条目及其 PNG。
    /// </summary>
    public HistoryAddResult Add(byte[]? pngBytes, HistorySource source, DateTimeOffset timestamp, bool enabled)
    {
        if (!enabled)
        {
            return new HistoryAddResult(null, false, Disabled: true, Error: null);
        }

        if (pngBytes is null || pngBytes.Length == 0 || !TryReadPngSize(pngBytes, out int width, out int height))
        {
            return new HistoryAddResult(null, false, false, "PNG 数据无效");
        }

        try
        {
            Directory.CreateDirectory(DirectoryPath);

            // 读现有条目（不触发额外重建修复失败影响写入），按时间倒序合并。
            var existing = new List<HistoryEntry>(Load().Entries);
            DateTimeOffset local = timestamp.ToLocalTime();
            string id = string.Empty;
            string fileName = string.Empty;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                string guid = Guid.NewGuid().ToString("N")[..8];
                fileName = $"{local.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture)}_{HistorySources.ToSettingsValue(source)}_{guid}.png";
                id = Path.GetFileNameWithoutExtension(fileName);
                if (!File.Exists(Path.Combine(DirectoryPath, fileName)) && existing.All(e => !string.Equals(e.Id, id, StringComparison.Ordinal)))
                {
                    break;
                }
            }

            string targetPath = Path.Combine(DirectoryPath, fileName);
            string tempPath = targetPath + ".tmp";
            try
            {
                File.WriteAllBytes(tempPath, pngBytes);
                File.Move(tempPath, targetPath, overwrite: false);
            }
            catch
            {
                TryDeleteFile(tempPath);
                throw;
            }

            var entry = new HistoryEntry(id, fileName, timestamp, width, height, source);
            var merged = new List<HistoryEntry>(existing.Count + 1) { entry };
            merged.AddRange(existing);
            List<HistoryEntry> kept = SortAndTrim(merged, new List<string>(), out _);
            var evicted = merged.Where(e => kept.All(k => !string.Equals(k.Id, e.Id, StringComparison.Ordinal))).ToList();

            try
            {
                SaveIndex(kept);
            }
            catch
            {
                // 索引写失败：回滚刚写入的新 PNG，保持原历史不变。
                TryDeleteFile(targetPath);
                throw;
            }

            foreach (HistoryEntry old in evicted)
            {
                TryDeleteFile(Path.Combine(DirectoryPath, old.FileName));
            }

            return new HistoryAddResult(entry, true, false, null);
        }
        catch (Exception ex)
        {
            return new HistoryAddResult(null, false, false, ex.Message);
        }
    }

    /// <summary>
    /// v0.22：写入一条 GIF 动图历史：FileName 为 PNG 首帧缩略图，GifFileName 为同基名 .gif 动画文件；
    /// 删除/清空/淘汰时同时删除两个文件；load/rebuild 兼容缺失 gif 文件时降级为仅首帧。
    /// </summary>
    public HistoryAddResult AddGif(byte[]? firstFramePng, byte[]? gifBytes, HistorySource source, DateTimeOffset timestamp, bool enabled)
    {
        if (!enabled)
        {
            return new HistoryAddResult(null, false, Disabled: true, Error: null);
        }

        if (firstFramePng is null || firstFramePng.Length == 0 || !TryReadPngSize(firstFramePng, out int width, out int height))
        {
            return new HistoryAddResult(null, false, false, "PNG 首帧数据无效");
        }

        if (!IsGifBytes(gifBytes))
        {
            return new HistoryAddResult(null, false, false, "GIF 数据无效");
        }

        try
        {
            Directory.CreateDirectory(DirectoryPath);
            var existing = new List<HistoryEntry>(Load().Entries);
            DateTimeOffset local = timestamp.ToLocalTime();
            string id = string.Empty;
            string baseName = string.Empty;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                string guid = Guid.NewGuid().ToString("N")[..8];
                baseName = $"{local.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture)}_{HistorySources.ToSettingsValue(source)}_{guid}";
                id = baseName;
                if (!File.Exists(Path.Combine(DirectoryPath, baseName + ".png")) &&
                    !File.Exists(Path.Combine(DirectoryPath, baseName + ".gif")) &&
                    existing.All(e => !string.Equals(e.Id, id, StringComparison.Ordinal)))
                {
                    break;
                }
            }

            string pngFile = baseName + ".png";
            string gifFile = baseName + ".gif";
            string pngPath = Path.Combine(DirectoryPath, pngFile);
            string gifPath = Path.Combine(DirectoryPath, gifFile);
            string pngTemp = pngPath + ".tmp";
            string gifTemp = gifPath + ".tmp";
            try
            {
                File.WriteAllBytes(pngTemp, firstFramePng);
                File.WriteAllBytes(gifTemp, gifBytes!);
                File.Move(pngTemp, pngPath, overwrite: false);
                File.Move(gifTemp, gifPath, overwrite: false);
            }
            catch
            {
                TryDeleteFile(pngTemp);
                TryDeleteFile(gifTemp);
                TryDeleteFile(pngPath);
                TryDeleteFile(gifPath);
                throw;
            }

            var entry = new HistoryEntry(id, pngFile, timestamp, width, height, source, gifFile);
            var merged = new List<HistoryEntry>(existing.Count + 1) { entry };
            merged.AddRange(existing);
            List<HistoryEntry> kept = SortAndTrim(merged, new List<string>(), out _);
            var evicted = merged.Where(e => kept.All(k => !string.Equals(k.Id, e.Id, StringComparison.Ordinal))).ToList();
            try
            {
                SaveIndex(kept);
            }
            catch
            {
                TryDeleteFile(pngPath);
                TryDeleteFile(gifPath);
                throw;
            }

            foreach (HistoryEntry old in evicted)
            {
                DeleteEntryFiles(old);
            }

            return new HistoryAddResult(entry, true, false, null);
        }
        catch (Exception ex)
        {
            return new HistoryAddResult(null, false, false, ex.Message);
        }
    }

    private static bool IsGifBytes(byte[]? bytes) =>
        bytes is { Length: >= 13 } &&
        bytes[0] == (byte)'G' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'8' &&
        (bytes[4] == (byte)'7' || bytes[4] == (byte)'9') && bytes[5] == (byte)'a';

    /// <summary>v0.22：取得 GIF 条目的 GIF 文件完整路径（非 GIF 或文件名不安全返回 false）。</summary>
    public bool TryGetGifPath(HistoryEntry entry, out string path)
    {
        path = string.Empty;
        if (entry is null || string.IsNullOrWhiteSpace(entry.GifFileName) || !IsSafeFileName(entry.GifFileName) ||
            !entry.GifFileName.EndsWith(".gif", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        path = Path.Combine(DirectoryPath, entry.GifFileName);
        return true;
    }

    private void DeleteEntryFiles(HistoryEntry entry)
    {
        TryDeleteFile(Path.Combine(DirectoryPath, entry.FileName));
        if (!string.IsNullOrWhiteSpace(entry.GifFileName) && IsSafeFileName(entry.GifFileName))
        {
            TryDeleteFile(Path.Combine(DirectoryPath, entry.GifFileName));
        }
    }

    /// <summary>删除指定 Id 的条目与 PNG；未找到返回 false。</summary>
    public bool Delete(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return false;
        }

        try
        {
            List<HistoryEntry> entries = new(Load().Entries);
            HistoryEntry? found = entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.Ordinal));
            if (found is null)
            {
                return false;
            }

            entries.Remove(found);
            DeleteEntryFiles(found);
            SaveIndex(entries);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>清空全部历史（删除历史目录内所有 PNG 及临时文件并写空索引）；返回删除的 PNG 数量。</summary>
    public int Clear()
    {
        int removed = 0;
        try
        {
            if (!Directory.Exists(DirectoryPath))
            {
                return 0;
            }

            foreach (string file in Directory.EnumerateFiles(DirectoryPath))
            {
                string name = Path.GetFileName(file);
                bool isPng = name.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
                bool isGif = name.EndsWith(".gif", StringComparison.OrdinalIgnoreCase);
                if (!isPng && !isGif)
                {
                    continue;
                }

                if (TryDeleteFile(file) && isPng)
                {
                    removed++;
                }
            }

            foreach (string temp in Directory.EnumerateFiles(DirectoryPath, "*.tmp"))
            {
                TryDeleteFile(temp);
            }

            SaveIndex(Array.Empty<HistoryEntry>());
        }
        catch
        {
            // 清理尽可能进行；错误由调用方通过目录状态/日志观察，不抛到界面。
        }

        return removed;
    }

    /// <summary>取得条目的 PNG 完整路径（拒绝路径分隔符/相对路径等不安全文件名）。</summary>
    public bool TryGetPngPath(HistoryEntry entry, out string path)
    {
        path = string.Empty;
        if (entry is null || !IsSafeFileName(entry.FileName))
        {
            return false;
        }

        path = Path.Combine(DirectoryPath, entry.FileName);
        return true;
    }

    /// <summary>从 PNG 字节解析 IHDR 宽高（校验 PNG 签名与 IHDR）；非法返回 false。</summary>
    public static bool TryReadPngSize(ReadOnlySpan<byte> png, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (png.Length < 24)
        {
            return false;
        }

        for (int i = 0; i < PngSignature.Length; i++)
        {
            if (png[i] != PngSignature[i])
            {
                return false;
            }
        }

        if (png[12] != (byte)'I' || png[13] != (byte)'H' || png[14] != (byte)'D' || png[15] != (byte)'R')
        {
            return false;
        }

        int w = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
        int h = (png[20] << 24) | (png[21] << 16) | (png[22] << 8) | png[23];
        if (w <= 0 || h <= 0)
        {
            return false;
        }

        width = w;
        height = h;
        return true;
    }

    private static bool TryReadPngSizeFromFile(string path, out int width, out int height)
    {
        width = 0;
        height = 0;
        try
        {
            if (!File.Exists(path))
            {
                return false;
            }

            Span<byte> header = stackalloc byte[24];
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            int read = 0;
            while (read < header.Length)
            {
                int n = stream.Read(header[read..]);
                if (n <= 0)
                {
                    break;
                }

                read += n;
            }

            return read == header.Length && TryReadPngSize(header, out width, out height);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsSafeFileName(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) &&
        string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) &&
        fileName.IndexOfAny(new[] { '/', '\\', ':' }) < 0 &&
        fileName != "." && fileName != "..";

    private List<HistoryEntry>? ParseIndex(string json, List<string> warnings, out bool hadInvalidEntries)
    {
        hadInvalidEntries = false;
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !TryGetProperty(root, "entries", out JsonElement entriesElement) ||
                entriesElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var result = new List<HistoryEntry>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int index = 0;
            foreach (JsonElement item in entriesElement.EnumerateArray())
            {
                index++;
                HistoryEntry? entry = ParseEntry(item);
                if (entry is null)
                {
                    warnings.Add($"忽略损坏的历史条目 #{index}");
                    hadInvalidEntries = true;
                    continue;
                }

                if (!ids.Add(entry.Id))
                {
                    warnings.Add($"忽略重复的历史条目 #{index}（{entry.Id}）");
                    hadInvalidEntries = true;
                    continue;
                }

                string path = Path.Combine(DirectoryPath, entry.FileName);
                if (!File.Exists(path))
                {
                    warnings.Add($"忽略缺失文件的历史条目 #{index}（{entry.FileName}）");
                    hadInvalidEntries = true;
                    continue;
                }

                result.Add(entry);
            }

            return result;
        }
        catch
        {
            return null;
        }
    }

    private HistoryEntry? ParseEntry(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        string? file = GetString(item, "file");
        if (!IsSafeFileName(file) || !file!.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string? id = GetString(item, "id");
        if (string.IsNullOrWhiteSpace(id))
        {
            id = Path.GetFileNameWithoutExtension(file);
        }

        if (!TryGetTimestamp(item, out DateTimeOffset timestamp))
        {
            return null;
        }

        if (!TryGetInt(item, "width", out int width) || !TryGetInt(item, "height", out int height) || width <= 0 || height <= 0)
        {
            return null;
        }

        if (!HistorySources.TryParse(GetString(item, "source"), out HistorySource source))
        {
            return null;
        }

        string path = Path.Combine(DirectoryPath, file);
        if (!TryReadPngSizeFromFile(path, out int actualWidth, out int actualHeight))
        {
            return null;
        }

        string? gifFile = GetString(item, "gifFile");
        if (string.IsNullOrWhiteSpace(gifFile) ||
            !IsSafeFileName(gifFile) ||
            !gifFile.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(Path.Combine(DirectoryPath, gifFile)))
        {
            gifFile = null;
        }

        // 宽高以实际 PNG 为准（元数据错误时修复；不影响有效条目）。
        return new HistoryEntry(id, file, timestamp, actualWidth, actualHeight, source, gifFile);
    }

    private List<HistoryEntry> RebuildFromFiles(List<string> warnings)
    {
        var entries = new List<HistoryEntry>();
        if (!Directory.Exists(DirectoryPath))
        {
            return entries;
        }

        foreach (string path in Directory.EnumerateFiles(DirectoryPath, "*.png", SearchOption.TopDirectoryOnly))
        {
            string fileName = Path.GetFileName(path);
            if (!IsSafeFileName(fileName))
            {
                continue;
            }

            try
            {
                if (!TryReadPngSizeFromFile(path, out int width, out int height))
                {
                    warnings.Add($"忽略损坏的 PNG 历史文件（{fileName}）");
                    continue;
                }

                (DateTimeOffset timestamp, HistorySource source) = ParseFileNameMetadata(fileName, File.GetLastWriteTimeUtc(path));
                string? gifSidecar = null;
                if (source == HistorySource.Gif)
                {
                    string candidate = Path.Combine(DirectoryPath, Path.GetFileNameWithoutExtension(fileName) + ".gif");
                    if (File.Exists(candidate))
                    {
                        gifSidecar = Path.GetFileName(candidate);
                    }
                }

                entries.Add(new HistoryEntry(Path.GetFileNameWithoutExtension(fileName), fileName, timestamp, width, height, source, gifSidecar));
            }
            catch (Exception ex)
            {
                warnings.Add($"读取历史 PNG 失败（{fileName}：{ex.Message}）");
            }
        }

        List<HistoryEntry> kept = SortAndTrim(entries, warnings, out _);
        return kept;
    }

    private static (DateTimeOffset Timestamp, HistorySource Source) ParseFileNameMetadata(string fileName, DateTime fallbackUtc)
    {
        string baseName = Path.GetFileNameWithoutExtension(fileName);
        string[] parts = baseName.Split('_');
        if (parts.Length >= 5 &&
            DateTime.TryParseExact(parts[0] + "_" + parts[1] + "_" + parts[2], "yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTime local))
        {
            HistorySource source = HistorySources.TryParse(parts[3], out HistorySource parsed) ? parsed : HistorySource.Screenshot;
            return (new DateTimeOffset(local), source);
        }

        return (new DateTimeOffset(fallbackUtc.ToLocalTime()), HistorySource.Screenshot);
    }

    private static List<HistoryEntry> Sort(IEnumerable<HistoryEntry> entries) =>
        entries
            .OrderByDescending(e => e.Timestamp)
            .ThenBy(e => e.Id, StringComparer.Ordinal)
            .ToList();

    private List<HistoryEntry> SortAndTrim(IEnumerable<HistoryEntry> entries, List<string> warnings, out bool trimmed)
    {
        var sorted = Sort(entries);
        trimmed = false;
        if (sorted.Count <= MaxEntries)
        {
            return sorted;
        }

        trimmed = true;
        var kept = sorted.GetRange(0, MaxEntries);
        var removed = sorted.GetRange(MaxEntries, sorted.Count - MaxEntries);
        foreach (HistoryEntry entry in removed)
        {
            warnings.Add($"历史超过上限 {MaxEntries}，淘汰最旧条目（{entry.FileName}）");
            DeleteEntryFiles(entry);
        }

        return kept;
    }

    private void SaveIndex(IReadOnlyList<HistoryEntry> entries)
    {
        Directory.CreateDirectory(DirectoryPath);
        var options = new JsonWriterOptions
        {
            Indented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, options))
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", IndexVersion);
            writer.WriteString("updatedAt", DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture));
            writer.WriteStartArray("entries");
            foreach (HistoryEntry entry in entries)
            {
                writer.WriteStartObject();
                writer.WriteString("id", entry.Id);
                writer.WriteString("file", entry.FileName);
                writer.WriteString("timestamp", entry.Timestamp.ToString("o", CultureInfo.InvariantCulture));
                writer.WriteNumber("width", entry.Width);
                writer.WriteNumber("height", entry.Height);
                writer.WriteString("source", HistorySources.ToSettingsValue(entry.Source));
                if (!string.IsNullOrWhiteSpace(entry.GifFileName))
                {
                    writer.WriteString("gifFile", entry.GifFileName);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        string tempPath = IndexPath + ".tmp";
        File.WriteAllText(tempPath, Encoding.UTF8.GetString(stream.ToArray()) + "\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(tempPath, IndexPath, overwrite: true);
    }

    private string? GetString(JsonElement obj, string name) =>
        TryGetProperty(obj, name, out JsonElement el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;

    private static bool TryGetInt(JsonElement obj, string name, out int value)
    {
        value = 0;
        return TryGetProperty(obj, name, out JsonElement el) &&
               el.ValueKind == JsonValueKind.Number &&
               el.TryGetInt32(out value);
    }

    private static bool TryGetTimestamp(JsonElement obj, out DateTimeOffset timestamp)
    {
        timestamp = default;
        string? raw = TryGetProperty(obj, "timestamp", out JsonElement el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;
        return !string.IsNullOrWhiteSpace(raw) &&
               DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out timestamp);
    }

    private static bool TryGetProperty(JsonElement obj, string name, out JsonElement value)
    {
        foreach (JsonProperty property in obj.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static bool TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
                return true;
            }
        }
        catch
        {
            // 删除失败不影响索引/主流程。
        }

        return false;
    }
}
