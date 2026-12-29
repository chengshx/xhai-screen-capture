namespace XhaiScreenCapture.Core.Annotations;

/// <summary>
/// 标注撤销/重做栈。默认容量 100 步（远大于 v0.1 要求的 20 步）。
/// v0.1–v0.13：每个已提交标注为一步；v0.14 起：
/// - 新增标注（Add）、替换选中标注（Replace：移动/改色/改线宽/改文字）与删除标注（RemoveAt）统一进入同一撤销/重做栈；
/// - 以“每次操作后的完整生效标注快照”保存状态：撤销/重做恢复当时的全部标注及其顺序；
/// - 标注数量超过容量时丢弃最早的已提交标注（与原行为一致）；撤销深度最多 Capacity 步。
/// </summary>
public sealed class AnnotationHistory
{
    public const int DefaultCapacity = 100;

    private readonly List<List<Annotation>> _states = new() { new List<Annotation>() };
    private int _index;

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
    public int AppliedCount => _states[_index].Count;

    /// <summary>可撤销步数。</summary>
    public int UndoCount => _index;

    /// <summary>可重做步数。</summary>
    public int RedoCount => _states.Count - 1 - _index;

    public Annotation? LastApplied => _states[_index].Count > 0 ? _states[_index][^1] : null;

    public Annotation this[int index]
    {
        get
        {
            List<Annotation> current = _states[_index];
            if (index < 0 || index >= current.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return current[index];
        }
    }

    /// <summary>提交一个新标注；会清空重做栈。超过容量时丢弃最早标注并重建对应前缀历史。</summary>
    public void Add(Annotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);

        var next = new List<Annotation>(_states[_index]) { annotation };
        if (next.Count > Capacity)
        {
            // 与原实现一致：仅保留最后 Capacity 个标注，并可逐步撤销回空状态 / 重做恢复。
            int skip = next.Count - Capacity;
            _states.Clear();
            _states.Add(new List<Annotation>());
            var prefix = new List<Annotation>(Capacity);
            for (int i = skip; i < next.Count; i++)
            {
                prefix = new List<Annotation>(prefix) { next[i] };
                _states.Add(prefix);
            }

            _index = _states.Count - 1;
            return;
        }

        PushState(next);
    }

    /// <summary>
    /// v0.16：一次提交多个标注（自动打码一次生成的全部区域马赛克）作为单独一步撤销/重做。
    /// 本次提交内部不再拆分步骤；超过容量时保留最后 Capacity 个标注作为一步状态。
    /// </summary>
    public void AddRange(IEnumerable<Annotation> annotations)
    {
        ArgumentNullException.ThrowIfNull(annotations);
        var additions = new List<Annotation>();
        foreach (Annotation annotation in annotations)
        {
            ArgumentNullException.ThrowIfNull(annotation);
            additions.Add(annotation);
        }

        if (additions.Count == 0)
        {
            return;
        }

        var next = new List<Annotation>(_states[_index]);
        next.AddRange(additions);
        if (next.Count > Capacity)
        {
            // 单步撤销语义优先：裁剪最早标注，使本次新增全部保留在同一步状态中（撤销回到裁剪后的此前状态）。
            int skip = next.Count - Capacity;
            var baseState = new List<Annotation>(Capacity);
            for (int i = 0; i < skip; i++)
            {
                baseState.Add(next[i]);
            }

            var trimmed = new List<Annotation>(Capacity);
            for (int i = skip; i < next.Count; i++)
            {
                trimmed.Add(next[i]);
            }

            _states.RemoveRange(_index + 1, _states.Count - 1 - _index);
            _states[_index] = baseState;
            _states.Add(trimmed);
            _index = _states.Count - 1;
            while (_index > Capacity)
            {
                _states.RemoveAt(0);
                _index--;
            }

            return;
        }

        PushState(next);
    }

    /// <summary>替换指定生效下标的标注（v0.14：移动/改色/改线宽/编辑文字）；无变化或下标无效时返回 false。</summary>
    public bool Replace(int index, Annotation annotation)
    {
        ArgumentNullException.ThrowIfNull(annotation);
        List<Annotation> current = _states[_index];
        if (index < 0 || index >= current.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        if (Equals(current[index], annotation))
        {
            return false;
        }

        var next = new List<Annotation>(current);
        next[index] = annotation;
        PushState(next);
        return true;
    }

    /// <summary>删除指定生效下标的标注（v0.14：选择工具 Delete/Backspace）；作为一步可撤销操作。</summary>
    public bool RemoveAt(int index)
    {
        List<Annotation> current = _states[_index];
        if (index < 0 || index >= current.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var next = new List<Annotation>(current);
        next.RemoveAt(index);
        PushState(next);
        return true;
    }

    public bool Undo()
    {
        if (_index == 0)
        {
            return false;
        }

        _index--;
        return true;
    }

    public bool Redo()
    {
        if (_index >= _states.Count - 1)
        {
            return false;
        }

        _index++;
        return true;
    }

    /// <summary>当前生效标注的快照（用于导出/测试）。</summary>
    public IReadOnlyList<Annotation> Snapshot() => _states[_index].ToArray();

    public void Clear()
    {
        _states.Clear();
        _states.Add(new List<Annotation>());
        _index = 0;
    }

    private void PushState(List<Annotation> next)
    {
        if (_index < _states.Count - 1)
        {
            _states.RemoveRange(_index + 1, _states.Count - 1 - _index);
        }

        _states.Add(next);
        _index = _states.Count - 1;

        // 撤销步数上限 = Capacity；丢弃最早的基态快照后仍可回退到该基态（不再继续往前撤销）。
        while (_index > Capacity)
        {
            _states.RemoveAt(0);
            _index--;
        }
    }
}
