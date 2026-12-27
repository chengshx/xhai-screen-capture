namespace XhaiScreenCapture.Core.Geometry;

/// <summary>
/// 物理像素矩形。X/Y 为左上角（包含），Right/Bottom 为右下边界（不包含）。
/// 所有选区、窗口高亮与标注坐标都使用该类型，避免与 WPF DIP 混用。
/// </summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public int Left => X;
    public int Top => Y;
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public static PixelRect FromEdges(int left, int top, int right, int bottom) =>
        new(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));

    /// <summary>由任意两个对角点构造规范化矩形（自动交换左右/上下）。</summary>
    public static PixelRect FromPoints(PixelPoint a, PixelPoint b) =>
        FromEdges(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));

    public bool Contains(PixelPoint point) =>
        !IsEmpty && point.X >= X && point.X < Right && point.Y >= Y && point.Y < Bottom;

    /// <summary>包含四个边界（例如拖拽终点落在显示器右/下边界上）。</summary>
    public bool ContainsInclusive(PixelPoint point) =>
        !IsEmpty && point.X >= X && point.X <= Right && point.Y >= Y && point.Y <= Bottom;

    public PixelRect Intersect(PixelRect other)
    {
        int left = Math.Max(Left, other.Left);
        int top = Math.Max(Top, other.Top);
        int right = Math.Min(Right, other.Right);
        int bottom = Math.Min(Bottom, other.Bottom);
        return FromEdges(left, top, right, bottom);
    }

    public PixelRect Translate(int dx, int dy) => new(X + dx, Y + dy, Width, Height);

    public PixelRect Inflate(int dx, int dy) => new(X - dx, Y - dy, Math.Max(0, Width + dx * 2), Math.Max(0, Height + dy * 2));

    public static PixelRect FromLtrb(int left, int top, int right, int bottom) => FromEdges(left, top, right, bottom);
}
