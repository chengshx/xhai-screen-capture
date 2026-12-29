namespace XhaiScreenCapture.Core.Input;

/// <summary>v0.16 三个全局热键槽位（注册顺序：截图主热键 → 全屏截图 → 固定区域截图）。</summary>
public enum HotkeySlot
{
    Primary = 1,
    Fullscreen = 2,
    FixedRegion = 3,
}

public sealed record HotkeyRegistrationTarget(HotkeySlot Slot, HotkeyGesture Gesture);

/// <summary>
/// 三热键事务计划（纯逻辑）：任一值变化时先注销所有已注册槽位，再按 Primary → Fullscreen → FixedRegion 顺序注册新值；
/// 失败时按同样顺序恢复旧值中原本已注册的槽位。AnyValueChanged=false 时由调用方仅重试未注册项（不阻塞其它设置保存）。
/// </summary>
public sealed record HotkeySetTransition(
    bool AnyValueChanged,
    IReadOnlyList<HotkeySlot> UnregisterOrder,
    IReadOnlyList<HotkeyRegistrationTarget> RegisterOrder,
    IReadOnlyList<HotkeyRegistrationTarget> RollbackRegisterOrder);

/// <summary>
/// v0.16 三热键冲突与事务纯逻辑（供 App 保存事务与单测共用）：
/// - 主键（截图）、全屏热键（可空=禁用）、固定区域热键（可空=禁用）两两不得相同；
/// - 任一值变化（含启用/禁用）视为整体变化，需原子重注册并在失败时回滚三热键；
/// - 值均未变化时仅对未注册槽位单独重试，失败只警告不阻塞保存。
/// </summary>
public static class HotkeySetRules
{
    /// <summary>返回冲突说明（以句号结尾）；无冲突返回 null。</summary>
    public static string? FindConflict(HotkeyGesture primary, HotkeyGesture? fullscreen, HotkeyGesture? fixedRegion)
    {
        if (fullscreen is HotkeyGesture fs && fs == primary)
        {
            return $"全屏截图热键不能与截图热键相同（{primary.ToDisplayString()}）。";
        }

        if (fixedRegion is HotkeyGesture fxPrimary && fxPrimary == primary)
        {
            return $"固定区域截图热键不能与截图热键相同（{primary.ToDisplayString()}）。";
        }

        if (fixedRegion is HotkeyGesture fx && fullscreen is HotkeyGesture fsForFixed && fx == fsForFixed)
        {
            return $"固定区域截图热键不能与全屏截图热键相同（{fsForFixed.ToDisplayString()}）。";
        }

        return null;
    }

    public static HotkeySetTransition BuildTransition(
        HotkeyGesture oldPrimary,
        bool oldPrimaryRegistered,
        HotkeyGesture? oldFullscreen,
        bool oldFullscreenRegistered,
        HotkeyGesture? oldFixedRegion,
        bool oldFixedRegionRegistered,
        HotkeyGesture newPrimary,
        HotkeyGesture? newFullscreen,
        HotkeyGesture? newFixedRegion)
    {
        bool anyValueChanged = newPrimary != oldPrimary
            || newFullscreen != oldFullscreen
            || newFixedRegion != oldFixedRegion;
        if (!anyValueChanged)
        {
            return new HotkeySetTransition(
                false,
                Array.Empty<HotkeySlot>(),
                Array.Empty<HotkeyRegistrationTarget>(),
                Array.Empty<HotkeyRegistrationTarget>());
        }

        var unregister = new List<HotkeySlot>(3);
        if (oldPrimaryRegistered)
        {
            unregister.Add(HotkeySlot.Primary);
        }

        if (oldFullscreenRegistered)
        {
            unregister.Add(HotkeySlot.Fullscreen);
        }

        if (oldFixedRegionRegistered)
        {
            unregister.Add(HotkeySlot.FixedRegion);
        }

        var register = new List<HotkeyRegistrationTarget>(3)
        {
            new(HotkeySlot.Primary, newPrimary),
        };
        if (newFullscreen is HotkeyGesture newFs)
        {
            register.Add(new HotkeyRegistrationTarget(HotkeySlot.Fullscreen, newFs));
        }

        if (newFixedRegion is HotkeyGesture newFx)
        {
            register.Add(new HotkeyRegistrationTarget(HotkeySlot.FixedRegion, newFx));
        }

        var rollback = new List<HotkeyRegistrationTarget>(3);
        if (oldPrimaryRegistered)
        {
            rollback.Add(new HotkeyRegistrationTarget(HotkeySlot.Primary, oldPrimary));
        }

        if (oldFullscreenRegistered && oldFullscreen is HotkeyGesture oldFs)
        {
            rollback.Add(new HotkeyRegistrationTarget(HotkeySlot.Fullscreen, oldFs));
        }

        if (oldFixedRegionRegistered && oldFixedRegion is HotkeyGesture oldFx)
        {
            rollback.Add(new HotkeyRegistrationTarget(HotkeySlot.FixedRegion, oldFx));
        }

        return new HotkeySetTransition(true, unregister.AsReadOnly(), register.AsReadOnly(), rollback.AsReadOnly());
    }
}
