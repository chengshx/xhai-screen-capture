using XhaiScreenCapture.Core.Geometry;

namespace XhaiScreenCapture.Core.Selection;

/// <summary>
/// 多边形截图纯几何：点在多边形内（射线法/边界包含）、外接矩形、面积与合法性。
/// 坐标与选区一致，均为全局物理像素；多边形仅支持矩形外接框内的输出裁剪。
/// </summary>
public static class PolygonGeometry
{
    public const int MinVertices = 3;

    public static PixelRect GetBounds(IReadOnlyList<PixelPoint> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        if (vertices.Count == 0)
        {
            return default;
        }

        int minX = vertices[0].X;
        int minY = vertices[0].Y;
        int maxX = vertices[0].X;
        int maxY = vertices[0].Y;
        for (int i = 1; i < vertices.Count; i++)
        {
            PixelPoint p = vertices[i];
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
        }

        return PixelRect.FromLtrb(minX, minY, maxX, maxY);
    }

    public static double SignedArea(IReadOnlyList<PixelPoint> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        if (vertices.Count < 3)
        {
            return 0;
        }

        double sum = 0;
        for (int i = 0; i < vertices.Count; i++)
        {
            PixelPoint a = vertices[i];
            PixelPoint b = vertices[(i + 1) % vertices.Count];
            sum += (double)a.X * b.Y - (double)b.X * a.Y;
        }

        return sum / 2.0;
    }

    public static double Area(IReadOnlyList<PixelPoint> vertices) => Math.Abs(SignedArea(vertices));

    /// <summary>至少 3 个顶点、外接矩形非空且面积大于 0.5 平方像素（避免共线/重复点退化）。</summary>
    public static bool IsValidPolygon(IReadOnlyList<PixelPoint> vertices)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        if (vertices.Count < MinVertices)
        {
            return false;
        }

        PixelRect bounds = GetBounds(vertices);
        return bounds.Width >= 1 && bounds.Height >= 1 && Area(vertices) > 0.5;
    }

    /// <summary>点在多边形内（射线法）；includeBoundary 时落在边上也视为在内。</summary>
    public static bool Contains(IReadOnlyList<PixelPoint> vertices, PixelPoint point) =>
        ContainsPoint(vertices, point.X, point.Y, includeBoundary: true);

    public static bool ContainsPoint(IReadOnlyList<PixelPoint> vertices, double x, double y, bool includeBoundary = true)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        int n = vertices.Count;
        if (n < MinVertices)
        {
            return false;
        }

        if (includeBoundary)
        {
            for (int i = 0; i < n; i++)
            {
                PixelPoint a = vertices[i];
                PixelPoint b = vertices[(i + 1) % n];
                if (IsPointOnSegment(a, b, x, y))
                {
                    return true;
                }
            }
        }

        bool inside = false;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            double xi = vertices[i].X, yi = vertices[i].Y;
            double xj = vertices[j].X, yj = vertices[j].Y;
            bool intersects = (yi > y) != (yj > y);
            if (intersects)
            {
                double crossX = xi + (y - yi) * (xj - xi) / (yj - yi);
                if (x < crossX)
                {
                    inside = !inside;
                }
            }
        }

        return inside;
    }

    public static PixelPoint ClampPoint(PixelPoint point, PixelRect bounds)
    {
        if (bounds.IsEmpty)
        {
            return point;
        }

        return new PixelPoint(
            Math.Clamp(point.X, bounds.Left, bounds.Right),
            Math.Clamp(point.Y, bounds.Top, bounds.Bottom));
    }

    private static bool IsPointOnSegment(PixelPoint a, PixelPoint b, double x, double y)
    {
        const double epsilon = 1e-9;
        double cross = (x - a.X) * (b.Y - a.Y) - (y - a.Y) * (b.X - a.X);
        if (Math.Abs(cross) > epsilon)
        {
            return false;
        }

        return x >= Math.Min(a.X, b.X) - epsilon && x <= Math.Max(a.X, b.X) + epsilon &&
               y >= Math.Min(a.Y, b.Y) - epsilon && y <= Math.Max(a.Y, b.Y) + epsilon;
    }
}

/// <summary>
/// 多边形截图交互状态机：开始 → 逐点添加（可撤销上一顶点）→ 闭合（至少 3 个非退化顶点）→ 闭合后可拖动顶点/整体移动；
/// 取消后回到初始状态。坐标始终夹紧在所在显示器物理范围内。
/// </summary>
public sealed class PolygonCapture
{
    private readonly List<PixelPoint> _vertices = new();

    public IReadOnlyList<PixelPoint> Vertices => _vertices;

    /// <summary>正在逐点编辑（尚未闭合）。</summary>
    public bool IsEditing { get; private set; }

    /// <summary>已闭合，等同选区。</summary>
    public bool IsClosed { get; private set; }

    public bool IsActive => IsEditing || IsClosed;

    public int VertexCount => _vertices.Count;

    public PixelRect Bounds => PolygonGeometry.GetBounds(_vertices);

    public bool CanClose => IsEditing && IsClosed == false && PolygonGeometry.IsValidPolygon(_vertices);

    public void Begin()
    {
        _vertices.Clear();
        IsEditing = true;
        IsClosed = false;
    }

    public bool AddVertex(PixelPoint point, PixelRect monitorBounds)
    {
        if (!IsEditing || IsClosed)
        {
            return false;
        }

        PixelPoint clamped = PolygonGeometry.ClampPoint(point, monitorBounds);
        if (_vertices.Count > 0 && _vertices[^1] == clamped)
        {
            return false;
        }

        _vertices.Add(clamped);
        return true;
    }

    public bool UndoLastVertex()
    {
        if (!IsEditing || IsClosed || _vertices.Count == 0)
        {
            return false;
        }

        _vertices.RemoveAt(_vertices.Count - 1);
        return true;
    }

    public bool TryClose(out PixelRect bounds)
    {
        bounds = default;
        if (!CanClose)
        {
            return false;
        }

        bounds = PolygonGeometry.GetBounds(_vertices);
        IsEditing = false;
        IsClosed = true;
        return true;
    }

    public bool MoveVertex(int index, PixelPoint point, PixelRect monitorBounds)
    {
        if (!IsClosed || index < 0 || index >= _vertices.Count)
        {
            return false;
        }

        PixelPoint clamped = PolygonGeometry.ClampPoint(point, monitorBounds);
        if (_vertices[index] == clamped)
        {
            return false;
        }

        _vertices[index] = clamped;
        return true;
    }

    /// <summary>闭合后将全部顶点整体平移（用于方向键微移），撞到显示器边界时按实际可移动距离夹紧。</summary>
    public PixelRect Translate(int dx, int dy, PixelRect monitorBounds)
    {
        PixelRect bounds = Bounds;
        if (!IsClosed || bounds.IsEmpty || monitorBounds.IsEmpty)
        {
            return bounds;
        }

        int minDx = monitorBounds.Left - bounds.Left;
        int maxDx = monitorBounds.Right - bounds.Right;
        int minDy = monitorBounds.Top - bounds.Top;
        int maxDy = monitorBounds.Bottom - bounds.Bottom;
        int clampedDx = minDx <= maxDx ? Math.Clamp(dx, minDx, maxDx) : 0;
        int clampedDy = minDy <= maxDy ? Math.Clamp(dy, minDy, maxDy) : 0;
        if (clampedDx == 0 && clampedDy == 0)
        {
            return bounds;
        }

        for (int i = 0; i < _vertices.Count; i++)
        {
            _vertices[i] = new PixelPoint(_vertices[i].X + clampedDx, _vertices[i].Y + clampedDy);
        }

        return Bounds;
    }

    /// <summary>命中闭合多边形的顶点句柄（返回索引，-1 未命中）。</summary>
    public int HitTestVertex(PixelPoint point, int tolerancePx)
    {
        if (!IsClosed || tolerancePx < 0)
        {
            return -1;
        }

        int best = -1;
        long bestDistance = long.MaxValue;
        long toleranceSq = (long)tolerancePx * tolerancePx;
        for (int i = 0; i < _vertices.Count; i++)
        {
            long dx = point.X - _vertices[i].X;
            long dy = point.Y - _vertices[i].Y;
            long distance = dx * dx + dy * dy;
            if (distance <= toleranceSq && distance < bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }

        return best;
    }

    public void Cancel()
    {
        _vertices.Clear();
        IsEditing = false;
        IsClosed = false;
    }
}

/// <summary>
/// 多边形裁剪蒙版（纯逻辑，不依赖 WPF）：按外接矩形生成逐像素 0/255 alpha 掩码，
/// 并可把掩码应用到紧密排列的 BGRA 缓冲区（掩码外 alpha 置 0、RGB 清零），用于输出几何校验与单元测试。
/// </summary>
public static class PolygonMask
{
    public static byte[] BuildAlphaMask(IReadOnlyList<PixelPoint> vertices, PixelRect bounds)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        if (bounds.IsEmpty)
        {
            return Array.Empty<byte>();
        }

        if (!PolygonGeometry.IsValidPolygon(vertices))
        {
            throw new ArgumentException("多边形无效（至少 3 个非退化顶点）。", nameof(vertices));
        }

        var mask = new byte[bounds.Width * bounds.Height];
        for (int y = 0; y < bounds.Height; y++)
        {
            double py = bounds.Y + y + 0.5;
            int row = y * bounds.Width;
            for (int x = 0; x < bounds.Width; x++)
            {
                double px = bounds.X + x + 0.5;
                if (PolygonGeometry.ContainsPoint(vertices, px, py, includeBoundary: false))
                {
                    mask[row + x] = 255;
                }
            }
        }

        return mask;
    }

    /// <summary>
    /// 将 alpha 掩码应用到 BGRA 缓冲区，返回新的紧密排列 BGRA 数组；掩码为 0 的像素变为 (0,0,0,0)。
    /// </summary>
    public static byte[] ApplyAlphaMask(ReadOnlySpan<byte> bgra, int width, int height, int stride, ReadOnlySpan<byte> mask)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "位图宽高必须大于 0。");
        }

        if (stride < width * 4)
        {
            throw new ArgumentOutOfRangeException(nameof(stride), "stride 小于 width * 4。");
        }

        if (bgra.Length < stride * height)
        {
            throw new ArgumentException("像素缓冲区长度不足。", nameof(bgra));
        }

        if (mask.Length < width * height)
        {
            throw new ArgumentException("掩码长度不足。", nameof(mask));
        }

        var output = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            int srcRow = y * stride;
            int dstRow = y * width * 4;
            int maskRow = y * width;
            for (int x = 0; x < width; x++)
            {
                int si = srcRow + x * 4;
                int di = dstRow + x * 4;
                byte m = mask[maskRow + x];
                if (m == 0)
                {
                    continue;
                }

                output[di] = bgra[si];
                output[di + 1] = bgra[si + 1];
                output[di + 2] = bgra[si + 2];
                output[di + 3] = (byte)(bgra[si + 3] * m / 255);
            }
        }

        return output;
    }
}
