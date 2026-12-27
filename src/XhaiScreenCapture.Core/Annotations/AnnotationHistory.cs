namespace XhaiScreenCapture.Core.Annotations;

/// <summary>
/// 标注撤销/重做栈。默认容量 100 步（远大于 v0.1 要求的 20 步）；
/// 超出容量时丢弃最早的已提交标注。
/// </summary>
public sealed class AnnotationHistory
{
    public const int DefaultCapacity = 100;

    private readonly List<Annotation> _items = new();
    private int _applied;

    public AnnotationHistory(int capacity = DefaultCapacity)
    {
        if (capacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "容量至少为 1。");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    /// <summary>当前生效的标注数量（含可撤销步数）。</summary>
    public int AppliedCount => _applied;

    public int UndoCount => _applied;

    public int RedoCount => _items.Count - _applied;

    public Annotation? LastApplied => _applied > 0 ? _items[_applied - 1] : null;

    public Annotation this[int index]
    {
        get
        {
            if (index < 0 || index >= _applied)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _items[index];
        }
    }

    /// <summary>提交一个新标注；会清空重做栈。</summary>
    public void Add(Annotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);

        if (_applied < _items.Count)
        {
            _items.RemoveRange(_applied, _items.Count - _applied);
        }

        _items.Add(annotation);

        if (_items.Count > Capacity)
        {
            _items.RemoveRange(0, _items.Count - Capacity);
        }

        _applied = _items.Count;
    }

    public bool Undo()
    {
        if (_applied == 0)
        {
            return false;
        }

        _applied--;
        return true;
    }

    public bool Redo()
    {
        if (_applied >= _items.Count)
        {
            return false;
        }

        _applied++;
        return true;
    }

    /// <summary>当前生效标注的快照（用于导出/测试）。</summary>
    public IReadOnlyList<Annotation> Snapshot() => _items.GetRange(0, _applied);

    public void Clear()
    {
        _items.Clear();
        _applied = 0;
    }
}
