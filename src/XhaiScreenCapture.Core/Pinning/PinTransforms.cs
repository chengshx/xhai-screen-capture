using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Pinning;

/// <summary>v0.17 贴图图像变换：向右/向左旋转 90°、水平翻转、垂直翻转。</summary>
public enum PinTransformKind
{
    RotateRight90,
    RotateLeft90,
    FlipHorizontal,
    FlipVertical,
}

/// <summary>
/// 贴图图像变换纯逻辑（输入/输出均为 BGRA32 4 字节/像素、紧凑行距）：
/// - 旋转 90° 交换宽高；翻转保持宽高；
/// - 像素含 alpha 原样搬运（不变换颜色通道）。
/// </summary>
public static class PinImageTransform
{
    public static (int Width, int Height) GetTransformedSize(int width, int height, PinTransformKind kind)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "图像宽高必须大于 0。");
        }

        return kind is PinTransformKind.RotateRight90 or PinTransformKind.RotateLeft90
            ? (height, width)
            : (width, height);
    }

    public static byte[] TransformBgra(byte[] source, int width, int height, PinTransformKind kind)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "图像宽高必须大于 0。");
        }

        int required = checked(width * height * 4);
        if (source.Length < required)
        {
            throw new ArgumentException("源像素缓冲区长度不足。", nameof(source));
        }

        (int dstWidth, int dstHeight) = GetTransformedSize(width, height, kind);
        var destination = new byte[checked(dstWidth * dstHeight * 4)];
        for (int y = 0; y < dstHeight; y++)
        {
            for (int x = 0; x < dstWidth; x++)
            {
                int sourceX;
                int sourceY;
                switch (kind)
                {
                    case PinTransformKind.RotateRight90:
                        // 顺时针 90°：源 (sx, sy) → 目标 (height-1-sy, sx)，反算 sx=dy, sy=height-1-dx。
                        sourceX = y;
                        sourceY = height - 1 - x;
                        break;
                    case PinTransformKind.RotateLeft90:
                        // 逆时针 90°：源 (sx, sy) → 目标 (sy, width-1-sx)，反算 sx=width-1-dy, sy=dx。
                        sourceX = width - 1 - y;
                        sourceY = x;
                        break;
                    case PinTransformKind.FlipHorizontal:
                        sourceX = width - 1 - x;
                        sourceY = y;
                        break;
                    case PinTransformKind.FlipVertical:
                        sourceX = x;
                        sourceY = height - 1 - y;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(kind), kind, "未知贴图变换类型。");
                }

                int src = (sourceY * width + sourceX) * 4;
                int dst = (y * dstWidth + x) * 4;
                destination[dst] = source[src];
                destination[dst + 1] = source[src + 1];
                destination[dst + 2] = source[src + 2];
                destination[dst + 3] = source[src + 3];
            }
        }

        return destination;
    }
}

/// <summary>v0.17 贴图鼠标穿透窗口样式纯逻辑（WS_EX_TRANSPARENT=0x20，其余扩展样式位保持不变）。</summary>
public static class PinWindowStyles
{
    public const long WsExTransparent = 0x00000020L;

    public static long SetClickThrough(long exStyle, bool enabled) =>
        enabled ? (exStyle | WsExTransparent) : (exStyle & ~WsExTransparent);

    public static bool IsClickThrough(long exStyle) => (exStyle & WsExTransparent) != 0;
}

/// <summary>持久化索引中的单条贴图状态。</summary>
public sealed record PinState(int Id, string File, PixelRect Bounds, double Zoom, double Opacity);

/// <summary>从索引读取并通过文件校验后的可恢复贴图（含 PNG 字节）。</summary>
public sealed record PinRestoredRecord(int Id, string File, PixelRect Bounds, double Zoom, double Opacity, byte[] PngBytes);

/// <summary>退出保存时的贴图快照（当前变换后图像 PNG 字节 + 位置/缩放/透明度）。</summary>
public sealed record PinSnapshot(int Id, PixelRect Bounds, double Zoom, double Opacity, byte[] PngBytes);

public sealed record PinIndexParseResult(IReadOnlyList<PinState> Pins, IReadOnlyList<string> Warnings)
{
    public static PinIndexParseResult Empty { get; } = new(Array.Empty<PinState>(), Array.Empty<string>());
}

public sealed record PinStoreLoadResult(IReadOnlyList<PinRestoredRecord> Pins, IReadOnlyList<string> Warnings)
{
    public static PinStoreLoadResult Empty { get; } = new(Array.Empty<PinRestoredRecord>(), Array.Empty<string>());
}

/// <summary>
/// pins.json 编解码（纯逻辑）：
/// 格式 {"version":1,"pins":[{"id":1,"file":"pin_....png","x":..,"y":..,"width":..,"height":..,"zoom":1.0,"opacity":1.0}]}。
/// 容错：JSON 损坏/根节点非对象/版本不符 → 空并警告；坏条目（id/文件名/尺寸/字段类型非法）跳过并警告；
/// zoom 夹紧 0.1–8，opacity 夹紧 0.3–1.0。
/// </summary>
public static class PinStateCodec
{
    public const int CurrentVersion = 1;
    public const int MaxCoordinateMagnitude = 1_000_000;

    public static string Serialize(IReadOnlyList<PinState> states)
    {
        ArgumentNullException.ThrowIfNull(states);
        var sb = new System.Text.StringBuilder();
        sb.Append("{\n  \"version\": ").Append(CurrentVersion).Append(",\n  \"pins\": [");
        bool first = true;
        foreach (PinState state in states)
        {
            if (state is null || !IsValidState(state))
            {
                continue;
            }

            if (!first)
            {
                sb.Append(',');
            }

            first = false;
            sb.Append("\n    {\"id\": ").Append(state.Id)
                .Append(", \"file\": \"").Append(EscapeJson(state.File)).Append('"')
                .Append(", \"x\": ").Append(state.Bounds.X)
                .Append(", \"y\": ").Append(state.Bounds.Y)
                .Append(", \"width\": ").Append(state.Bounds.Width)
                .Append(", \"height\": ").Append(state.Bounds.Height)
                .Append(", \"zoom\": ").Append(state.Zoom.ToString("R", System.Globalization.CultureInfo.InvariantCulture))
                .Append(", \"opacity\": ").Append(state.Opacity.ToString("R", System.Globalization.CultureInfo.InvariantCulture))
                .Append('}');
        }

        sb.Append(first ? "]\n}\n" : "\n  ]\n}\n");
        return sb.ToString();
    }

    public static PinIndexParseResult Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return PinIndexParseResult.Empty;
        }

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(json);
            System.Text.Json.JsonElement root = document.RootElement;
            if (root.ValueKind != System.Text.Json.JsonValueKind.Object)
            {
                return new PinIndexParseResult(Array.Empty<PinState>(), new[] { "pins.json 根节点不是对象，已忽略" });
            }

            if (!TryGetProperty(root, "version", out System.Text.Json.JsonElement versionElement)
                || versionElement.ValueKind != System.Text.Json.JsonValueKind.Number
                || !versionElement.TryGetInt32(out int version)
                || version != CurrentVersion)
            {
                return new PinIndexParseResult(Array.Empty<PinState>(), new[] { "pins.json 版本无效，已忽略" });
            }

            if (!TryGetProperty(root, "pins", out System.Text.Json.JsonElement pinsElement)
                || pinsElement.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                return new PinIndexParseResult(Array.Empty<PinState>(), new[] { "pins.json 缺少 pins 数组，已忽略" });
            }

            var states = new List<PinState>();
            var warnings = new List<string>();
            var seenIds = new HashSet<int>();
            int index = 0;
            foreach (System.Text.Json.JsonElement item in pinsElement.EnumerateArray())
            {
                index++;
                if (item.ValueKind != System.Text.Json.JsonValueKind.Object)
                {
                    warnings.Add($"pins[{index}] 不是对象，已跳过");
                    continue;
                }

                int id = 0, x = 0, y = 0, width = 0, height = 0;
                string? rawFile = null;
                bool hasId = TryGetProperty(item, "id", out System.Text.Json.JsonElement idEl) && idEl.ValueKind == System.Text.Json.JsonValueKind.Number && idEl.TryGetInt32(out id) && id > 0;
                bool hasFile = TryGetProperty(item, "file", out System.Text.Json.JsonElement fileEl) && fileEl.ValueKind == System.Text.Json.JsonValueKind.String;
                rawFile = hasFile ? fileEl.GetString() : null;
                bool hasX = TryGetProperty(item, "x", out System.Text.Json.JsonElement xEl) && xEl.ValueKind == System.Text.Json.JsonValueKind.Number && xEl.TryGetInt32(out x);
                bool hasY = TryGetProperty(item, "y", out System.Text.Json.JsonElement yEl) && yEl.ValueKind == System.Text.Json.JsonValueKind.Number && yEl.TryGetInt32(out y);
                bool hasW = TryGetProperty(item, "width", out System.Text.Json.JsonElement wEl) && wEl.ValueKind == System.Text.Json.JsonValueKind.Number && wEl.TryGetInt32(out width);
                bool hasH = TryGetProperty(item, "height", out System.Text.Json.JsonElement hEl) && hEl.ValueKind == System.Text.Json.JsonValueKind.Number && hEl.TryGetInt32(out height);
                bool ok = hasId && hasFile && IsValidFileName(rawFile) && hasX && hasY && hasW && hasH;
                if (!ok || width <= 0 || height <= 0
                    || Math.Abs(x) > MaxCoordinateMagnitude || Math.Abs(y) > MaxCoordinateMagnitude
                    || width > MaxCoordinateMagnitude || height > MaxCoordinateMagnitude)
                {
                    warnings.Add($"pins[{index}] 字段缺失或无效，已跳过");
                    continue;
                }

                string file = rawFile!.Trim();
                if (!seenIds.Add(id))
                {
                    warnings.Add($"pins[{index}] id={id} 重复，已跳过");
                    continue;
                }

                double zoom = 1.0;
                if (TryGetProperty(item, "zoom", out System.Text.Json.JsonElement zoomEl)
                    && zoomEl.ValueKind == System.Text.Json.JsonValueKind.Number
                    && zoomEl.TryGetDouble(out double z)
                    && !double.IsNaN(z) && !double.IsInfinity(z))
                {
                    zoom = Math.Clamp(z, PinZoom.MinZoom, PinZoom.MaxZoom);
                    if (Math.Abs(zoom - z) > 1e-9)
                    {
                        warnings.Add($"pins[{index}] zoom={z} 超出范围，已夹紧为 {zoom}");
                    }
                }
                else
                {
                    warnings.Add($"pins[{index}] zoom 无效，已使用默认 1.0");
                }

                double opacity = PinZoom.DefaultOpacity;
                if (TryGetProperty(item, "opacity", out System.Text.Json.JsonElement opacityEl)
                    && opacityEl.ValueKind == System.Text.Json.JsonValueKind.Number
                    && opacityEl.TryGetDouble(out double o)
                    && !double.IsNaN(o) && !double.IsInfinity(o))
                {
                    opacity = Math.Clamp(o, PinZoom.MinOpacity, PinZoom.DefaultOpacity);
                    if (Math.Abs(opacity - o) > 1e-9)
                    {
                        warnings.Add($"pins[{index}] opacity={o} 超出范围，已夹紧为 {opacity}");
                    }
                }
                else
                {
                    warnings.Add($"pins[{index}] opacity 无效，已使用默认 1.0");
                }

                states.Add(new PinState(id, file, new PixelRect(x, y, width, height), Math.Round(zoom, 6), Math.Round(opacity, 6)));
            }

            return new PinIndexParseResult(states.AsReadOnly(), warnings.AsReadOnly());
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or ArgumentException)
        {
            return new PinIndexParseResult(Array.Empty<PinState>(), new[] { $"pins.json 解析失败，已忽略：{ex.Message}" });
        }
    }

    public static bool IsValidFileName(string? file)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            return false;
        }

        string trimmed = file.Trim();
        if (!trimmed.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || trimmed.Length > 128)
        {
            return false;
        }

        if (trimmed.Contains('/') || trimmed.Contains('\\') || trimmed.Contains("..", StringComparison.Ordinal) || trimmed.Contains(':'))
        {
            return false;
        }

        return string.Equals(trimmed, Path.GetFileName(trimmed), StringComparison.Ordinal);
    }

    private static bool IsValidState(PinState state) =>
        state.Id > 0
        && IsValidFileName(state.File)
        && state.Bounds.Width > 0 && state.Bounds.Height > 0
        && state.Bounds.Width <= MaxCoordinateMagnitude && state.Bounds.Height <= MaxCoordinateMagnitude
        && Math.Abs(state.Bounds.X) <= MaxCoordinateMagnitude && Math.Abs(state.Bounds.Y) <= MaxCoordinateMagnitude
        && !double.IsNaN(state.Zoom) && !double.IsInfinity(state.Zoom) && state.Zoom >= PinZoom.MinZoom && state.Zoom <= PinZoom.MaxZoom
        && !double.IsNaN(state.Opacity) && !double.IsInfinity(state.Opacity) && state.Opacity >= PinZoom.MinOpacity && state.Opacity <= PinZoom.DefaultOpacity;

    private static bool TryGetProperty(System.Text.Json.JsonElement root, string name, out System.Text.Json.JsonElement value)
    {
        foreach (System.Text.Json.JsonProperty property in root.EnumerateObject())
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

    private static string EscapeJson(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}

/// <summary>
/// 贴图持久化存储（v0.17）：%LOCALAPPDATA%\XhaiScreenCapture\pins\ 下保存 pins.json 与各贴图 PNG。
/// - Save 原子写索引（临时文件 + 覆盖移动），写新 PNG 后清理未被索引引用的旧 PNG；
/// - Load 对损坏索引返回空并警告；缺图/空图条目跳过并警告，保留其余条目。
/// </summary>
public sealed class PinStateStore
{
    public const string IndexFileName = "pins.json";

    public PinStateStore(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        DirectoryPath = Path.GetFullPath(directoryPath);
        IndexPath = Path.Combine(DirectoryPath, IndexFileName);
    }

    public string DirectoryPath { get; }

    public string IndexPath { get; }

    public PinStoreLoadResult Load()
    {
        if (!File.Exists(IndexPath))
        {
            return PinStoreLoadResult.Empty;
        }

        string json;
        try
        {
            json = File.ReadAllText(IndexPath, System.Text.Encoding.UTF8);
        }
        catch (Exception ex)
        {
            return new PinStoreLoadResult(Array.Empty<PinRestoredRecord>(), new[] { $"无法读取 pins.json：{ex.Message}" });
        }

        PinIndexParseResult parsed = PinStateCodec.Parse(json);
        var warnings = new List<string>(parsed.Warnings);
        var records = new List<PinRestoredRecord>();
        foreach (PinState state in parsed.Pins)
        {
            string path = Path.Combine(DirectoryPath, state.File);
            if (!File.Exists(path))
            {
                warnings.Add($"贴图文件缺失：{state.File}（id={state.Id}），已跳过");
                continue;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length == 0)
                {
                    warnings.Add($"贴图文件为空：{state.File}（id={state.Id}），已跳过");
                    continue;
                }

                records.Add(new PinRestoredRecord(state.Id, state.File, state.Bounds, state.Zoom, state.Opacity, bytes));
            }
            catch (Exception ex)
            {
                warnings.Add($"无法读取贴图文件：{state.File}（{ex.Message}），已跳过");
            }
        }

        return new PinStoreLoadResult(records.AsReadOnly(), warnings.AsReadOnly());
    }

    public void Save(IReadOnlyList<PinSnapshot> snapshots)
    {
        ArgumentNullException.ThrowIfNull(snapshots);
        Directory.CreateDirectory(DirectoryPath);

        var states = new List<PinState>();
        var writtenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PinSnapshot snapshot in snapshots)
        {
            if (snapshot is null || snapshot.Id <= 0 || snapshot.PngBytes is null || snapshot.PngBytes.Length == 0)
            {
                continue;
            }

            double zoom = Math.Clamp(double.IsFinite(snapshot.Zoom) ? snapshot.Zoom : 1.0, PinZoom.MinZoom, PinZoom.MaxZoom);
            double opacity = Math.Clamp(double.IsFinite(snapshot.Opacity) ? snapshot.Opacity : 1.0, PinZoom.MinOpacity, PinZoom.DefaultOpacity);
            if (snapshot.Bounds.Width <= 0 || snapshot.Bounds.Height <= 0
                || Math.Abs(snapshot.Bounds.X) > PinStateCodec.MaxCoordinateMagnitude || Math.Abs(snapshot.Bounds.Y) > PinStateCodec.MaxCoordinateMagnitude
                || snapshot.Bounds.Width > PinStateCodec.MaxCoordinateMagnitude || snapshot.Bounds.Height > PinStateCodec.MaxCoordinateMagnitude)
            {
                continue;
            }

            string file = $"pin_{snapshot.Id}_{Guid.NewGuid().ToString("N")[..8]}.png";
            File.WriteAllBytes(Path.Combine(DirectoryPath, file), snapshot.PngBytes);
            writtenFiles.Add(file);
            states.Add(new PinState(snapshot.Id, file, snapshot.Bounds, Math.Round(zoom, 6), Math.Round(opacity, 6)));
        }

        string json = PinStateCodec.Serialize(states);
        string tempPath = IndexPath + ".tmp";
        File.WriteAllText(tempPath, json, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(tempPath, IndexPath, overwrite: true);

        // 清理未被新索引引用的旧 PNG（只动本目录 .png）。
        try
        {
            foreach (string existing in Directory.EnumerateFiles(DirectoryPath, "*.png"))
            {
                string name = Path.GetFileName(existing);
                if (!writtenFiles.Contains(name))
                {
                    try
                    {
                        File.Delete(existing);
                    }
                    catch
                    {
                        // 忽略清理失败。
                    }
                }
            }
        }
        catch
        {
            // 忽略清理失败。
        }
    }

    /// <summary>清空持久化贴图（删除索引与目录内 PNG；目录不存在时为无操作）。</summary>
    public void Clear()
    {
        if (!Directory.Exists(DirectoryPath))
        {
            return;
        }

        try
        {
            if (File.Exists(IndexPath))
            {
                File.Delete(IndexPath);
            }

            foreach (string existing in Directory.EnumerateFiles(DirectoryPath, "*.png"))
            {
                try
                {
                    File.Delete(existing);
                }
                catch
                {
                    // 忽略清理失败。
                }
            }
        }
        catch
        {
            // 忽略清理失败。
        }
    }
}
