using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Input;

/// <summary>v0.16 三个全局热键槽位；v0.18 追加三个快捷动作热键槽位（注册顺序：主 → 全屏 → 固定区域 → 截图并保存 → 截图并贴图 → 截图并 OCR）。</summary>
public enum HotkeySlot
{
    Primary = 1,
    Fullscreen = 2,
    FixedRegion = 3,
    QuickSave = 4,
    QuickPin = 5,
    QuickOcr = 6,
    Gif = 7,
}

public sealed record HotkeyRegistrationTarget(HotkeySlot Slot, HotkeyGesture Gesture);

/// <summary>两个热键槽位之间的冲突详情（Message 以句号结尾）。</summary>
public sealed record HotkeyConflict(HotkeySlot First, HotkeySlot Second, HotkeyGesture Gesture, string Message);

/// <summary>
/// 热键事务计划（纯逻辑）：任一值变化时先注销所有已注册槽位，再按槽位顺序注册新值；
/// 失败时按同样顺序恢复旧值中原本已注册的槽位。AnyValueChanged=false 时由调用方仅重试未注册项（不阻塞其它设置保存）。
/// </summary>
public sealed record HotkeySetTransition(
    bool AnyValueChanged,
    IReadOnlyList<HotkeySlot> UnregisterOrder,
    IReadOnlyList<HotkeyRegistrationTarget> RegisterOrder,
    IReadOnlyList<HotkeyRegistrationTarget> RollbackRegisterOrder);

/// <summary>
/// 全局热键冲突与事务纯逻辑（v0.16 三热键 → v0.18 六热键，供 App 保存事务与单测共用）：
/// - 主键（截图）、全屏、固定区域、截图并保存、截图并贴图、截图并 OCR 六个热键（可空=禁用）两两不得相同；
/// - 任一值变化（含启用/禁用）视为整体变化，需原子重注册并在失败时回滚六热键；
/// - 值均未变化时仅对未注册槽位单独重试，失败只警告不阻塞保存。
/// 旧三热键重载保留，等价于后三个快捷动作热键均为 null。
/// </summary>
public static class HotkeySetRules
{
    private static readonly HotkeySlot[] OrderedSlots =
    {
        HotkeySlot.Primary,
        HotkeySlot.Fullscreen,
        HotkeySlot.FixedRegion,
        HotkeySlot.QuickSave,
        HotkeySlot.QuickPin,
        HotkeySlot.QuickOcr,
        HotkeySlot.Gif,
    };

    /// <summary>热键名称（用于冲突提示/日志）。</summary>
    public static string GetSlotDisplayName(HotkeySlot slot) => slot switch
    {
        HotkeySlot.Primary => Loc.T("截图热键"),
        HotkeySlot.Fullscreen => Loc.T("全屏截图热键"),
        HotkeySlot.FixedRegion => Loc.T("固定区域截图热键"),
        HotkeySlot.QuickSave => Loc.T("截图并保存热键"),
        HotkeySlot.QuickPin => Loc.T("截图并贴图热键"),
        HotkeySlot.QuickOcr => Loc.T("截图并 OCR 热键"),
        HotkeySlot.Gif => Loc.T("GIF 录屏热键"),
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "未知热键槽位。"),
    };

    /// <summary>热键短名称（用于设置页胶囊提示，如“与全屏热键冲突”）。</summary>
    public static string GetSlotShortName(HotkeySlot slot) => slot switch
    {
        HotkeySlot.Primary => Loc.T("截图热键"),
        HotkeySlot.Fullscreen => Loc.T("全屏热键"),
        HotkeySlot.FixedRegion => Loc.T("固定区域热键"),
        HotkeySlot.QuickSave => Loc.T("截图并保存热键"),
        HotkeySlot.QuickPin => Loc.T("截图并贴图热键"),
        HotkeySlot.QuickOcr => Loc.T("截图并 OCR 热键"),
        HotkeySlot.Gif => Loc.T("GIF 录屏热键"),
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "未知热键槽位。"),
    };

    /// <summary>三热键冲突检查（v0.16 兼容重载）：返回冲突说明（以句号结尾）；无冲突返回 null。</summary>
    public static string? FindConflict(HotkeyGesture primary, HotkeyGesture? fullscreen, HotkeyGesture? fixedRegion) =>
        FindConflict(primary, fullscreen, fixedRegion, null, null, null);

    /// <summary>六热键冲突检查：返回第一组冲突说明（以句号结尾）；无冲突返回 null。</summary>
    public static string? FindConflict(
        HotkeyGesture primary,
        HotkeyGesture? fullscreen,
        HotkeyGesture? fixedRegion,
        HotkeyGesture? quickSave,
        HotkeyGesture? quickPin,
        HotkeyGesture? quickOcr) =>
        FindConflict(primary, fullscreen, fixedRegion, quickSave, quickPin, quickOcr, null);

    /// <summary>v0.22 七热键（含 GIF 录屏）冲突检查：返回第一组冲突说明（以句号结尾）；无冲突返回 null。</summary>
    public static string? FindConflict(
        HotkeyGesture primary,
        HotkeyGesture? fullscreen,
        HotkeyGesture? fixedRegion,
        HotkeyGesture? quickSave,
        HotkeyGesture? quickPin,
        HotkeyGesture? quickOcr,
        HotkeyGesture? gif) =>
        FindConflictDetails(primary, fullscreen, fixedRegion, quickSave, quickPin, quickOcr, gif)?.Message;

    /// <summary>六热键冲突检查（v0.18 兼容重载）：等价于 GIF 热键禁用。</summary>
    public static HotkeyConflict? FindConflictDetails(
        HotkeyGesture primary,
        HotkeyGesture? fullscreen,
        HotkeyGesture? fixedRegion,
        HotkeyGesture? quickSave,
        HotkeyGesture? quickPin,
        HotkeyGesture? quickOcr) =>
        FindConflictDetails(primary, fullscreen, fixedRegion, quickSave, quickPin, quickOcr, null);

    /// <summary>七热键冲突检查：返回第一组冲突详情（按槽位顺序两两比较）；无冲突返回 null。</summary>
    public static HotkeyConflict? FindConflictDetails(
        HotkeyGesture primary,
        HotkeyGesture? fullscreen,
        HotkeyGesture? fixedRegion,
        HotkeyGesture? quickSave,
        HotkeyGesture? quickPin,
        HotkeyGesture? quickOcr,
        HotkeyGesture? gif)
    {
        HotkeyGesture?[] values = { primary, fullscreen, fixedRegion, quickSave, quickPin, quickOcr, gif };
        for (int i = 0; i < OrderedSlots.Length; i++)
        {
            if (values[i] is not HotkeyGesture first)
            {
                continue;
            }

            for (int j = i + 1; j < OrderedSlots.Length; j++)
            {
                if (values[j] is HotkeyGesture second && second == first)
                {
                    HotkeySlot firstSlot = OrderedSlots[i];
                    HotkeySlot secondSlot = OrderedSlots[j];
                    string message = Loc.F($"{GetSlotDisplayName(secondSlot)}不能与{GetSlotDisplayName(firstSlot)}相同（{first.ToDisplayString()}）。");
                    return new HotkeyConflict(firstSlot, secondSlot, first, message);
                }
            }
        }

        return null;
    }

    /// <summary>只检查指定槽位与其它槽位是否冲突（供设置页每个热键独立提示）。</summary>
    public static HotkeyConflict? FindConflictForSlot(
        HotkeySlot slot,
        HotkeyGesture primary,
        HotkeyGesture? fullscreen,
        HotkeyGesture? fixedRegion,
        HotkeyGesture? quickSave,
        HotkeyGesture? quickPin,
        HotkeyGesture? quickOcr) =>
        FindConflictForSlot(slot, primary, fullscreen, fixedRegion, quickSave, quickPin, quickOcr, null);

    /// <summary>v0.22 七热键单槽位冲突检查（含 GIF 录屏）。</summary>
    public static HotkeyConflict? FindConflictForSlot(
        HotkeySlot slot,
        HotkeyGesture primary,
        HotkeyGesture? fullscreen,
        HotkeyGesture? fixedRegion,
        HotkeyGesture? quickSave,
        HotkeyGesture? quickPin,
        HotkeyGesture? quickOcr,
        HotkeyGesture? gif)
    {
        HotkeySlot[] slots = OrderedSlots;
        HotkeyGesture?[] values = { primary, fullscreen, fixedRegion, quickSave, quickPin, quickOcr, gif };
        int index = Array.IndexOf(slots, slot);
        if (index < 0 || values[index] is not HotkeyGesture own)
        {
            return null;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            if (i == index || values[i] is not HotkeyGesture other || other != own)
            {
                continue;
            }

            if (i < index)
            {
                string message = Loc.F($"{GetSlotDisplayName(slots[index])}不能与{GetSlotDisplayName(slots[i])}相同（{own.ToDisplayString()}）。");
                return new HotkeyConflict(slots[i], slots[index], own, message);
            }
            else
            {
                string message = Loc.F($"{GetSlotDisplayName(slots[i])}不能与{GetSlotDisplayName(slots[index])}相同（{own.ToDisplayString()}）。");
                return new HotkeyConflict(slots[index], slots[i], own, message);
            }
        }

        return null;
    }

    /// <summary>三热键事务计划（v0.16 兼容重载）。</summary>
    public static HotkeySetTransition BuildTransition(
        HotkeyGesture oldPrimary,
        bool oldPrimaryRegistered,
        HotkeyGesture? oldFullscreen,
        bool oldFullscreenRegistered,
        HotkeyGesture? oldFixedRegion,
        bool oldFixedRegionRegistered,
        HotkeyGesture newPrimary,
        HotkeyGesture? newFullscreen,
        HotkeyGesture? newFixedRegion) =>
        BuildTransition(
            oldPrimary,
            oldPrimaryRegistered,
            oldFullscreen,
            oldFullscreenRegistered,
            oldFixedRegion,
            oldFixedRegionRegistered,
            null,
            false,
            null,
            false,
            null,
            false,
            newPrimary,
            newFullscreen,
            newFixedRegion,
            null,
            null,
            null);

    /// <summary>六热键事务计划（v0.18）：按固定槽位顺序注销/注册/回滚。</summary>
    public static HotkeySetTransition BuildTransition(
        HotkeyGesture oldPrimary,
        bool oldPrimaryRegistered,
        HotkeyGesture? oldFullscreen,
        bool oldFullscreenRegistered,
        HotkeyGesture? oldFixedRegion,
        bool oldFixedRegionRegistered,
        HotkeyGesture? oldQuickSave,
        bool oldQuickSaveRegistered,
        HotkeyGesture? oldQuickPin,
        bool oldQuickPinRegistered,
        HotkeyGesture? oldQuickOcr,
        bool oldQuickOcrRegistered,
        HotkeyGesture newPrimary,
        HotkeyGesture? newFullscreen,
        HotkeyGesture? newFixedRegion,
        HotkeyGesture? newQuickSave,
        HotkeyGesture? newQuickPin,
        HotkeyGesture? newQuickOcr) =>
        BuildTransition(
            oldPrimary, oldPrimaryRegistered, oldFullscreen, oldFullscreenRegistered,
            oldFixedRegion, oldFixedRegionRegistered, oldQuickSave, oldQuickSaveRegistered,
            oldQuickPin, oldQuickPinRegistered, oldQuickOcr, oldQuickOcrRegistered, null, false,
            newPrimary, newFullscreen, newFixedRegion, newQuickSave, newQuickPin, newQuickOcr, null);

    /// <summary>v0.22 七热键事务计划（加入 GIF 录屏）：按固定槽位顺序注销/注册/回滚。</summary>
    public static HotkeySetTransition BuildTransition(
        HotkeyGesture oldPrimary,
        bool oldPrimaryRegistered,
        HotkeyGesture? oldFullscreen,
        bool oldFullscreenRegistered,
        HotkeyGesture? oldFixedRegion,
        bool oldFixedRegionRegistered,
        HotkeyGesture? oldQuickSave,
        bool oldQuickSaveRegistered,
        HotkeyGesture? oldQuickPin,
        bool oldQuickPinRegistered,
        HotkeyGesture? oldQuickOcr,
        bool oldQuickOcrRegistered,
        HotkeyGesture? oldGif,
        bool oldGifRegistered,
        HotkeyGesture newPrimary,
        HotkeyGesture? newFullscreen,
        HotkeyGesture? newFixedRegion,
        HotkeyGesture? newQuickSave,
        HotkeyGesture? newQuickPin,
        HotkeyGesture? newQuickOcr,
        HotkeyGesture? newGif,
        IReadOnlyCollection<HotkeySlot>? skipRegister = null)
    {
        bool anyValueChanged = newPrimary != oldPrimary
            || newFullscreen != oldFullscreen
            || newFixedRegion != oldFixedRegion
            || newQuickSave != oldQuickSave
            || newQuickPin != oldQuickPin
            || newQuickOcr != oldQuickOcr
            || newGif != oldGif;
        if (!anyValueChanged)
        {
            return new HotkeySetTransition(
                false,
                Array.Empty<HotkeySlot>(),
                Array.Empty<HotkeyRegistrationTarget>(),
                Array.Empty<HotkeyRegistrationTarget>());
        }

        HotkeyGesture?[] oldGestures = { oldPrimary, oldFullscreen, oldFixedRegion, oldQuickSave, oldQuickPin, oldQuickOcr, oldGif };
        bool[] oldRegistered = { oldPrimaryRegistered, oldFullscreenRegistered, oldFixedRegionRegistered, oldQuickSaveRegistered, oldQuickPinRegistered, oldQuickOcrRegistered, oldGifRegistered };
        HotkeyGesture?[] newGestures = { newPrimary, newFullscreen, newFixedRegion, newQuickSave, newQuickPin, newQuickOcr, newGif };

        var unregister = new List<HotkeySlot>(7);
        var register = new List<HotkeyRegistrationTarget>(7);
        var rollback = new List<HotkeyRegistrationTarget>(7);
        for (int i = 0; i < OrderedSlots.Length; i++)
        {
            HotkeySlot slot = OrderedSlots[i];
            if (oldRegistered[i])
            {
                unregister.Add(slot);
            }

            if (newGestures[i] is HotkeyGesture newGesture && (skipRegister is null || !skipRegister.Contains(slot)))
            {
                register.Add(new HotkeyRegistrationTarget(slot, newGesture));
            }

            if (oldRegistered[i] && oldGestures[i] is HotkeyGesture oldGesture)
            {
                rollback.Add(new HotkeyRegistrationTarget(slot, oldGesture));
            }
        }

        return new HotkeySetTransition(true, unregister.AsReadOnly(), register.AsReadOnly(), rollback.AsReadOnly());
    }
}

/// <summary>
/// v0.24 热键占用与设置保存策略（纯逻辑，供设置页校验与 App 保存预处理共用）：
/// - 打开设置时即已占用/未注册成功且用户未改动的槽位不再阻塞保存：可选槽位保存时自动留空禁用并提示；
///   主热键模型不支持留空，保留原值但跳过注册并提示；
/// - 用户主动输入/录制的新热键仍按原有可用性校验拦截，不在此策略范围。
/// </summary>
public static class HotkeyOccupancyRules
{
    /// <summary>设置页：初始已配置但未注册成功、当前文本未改动且探测仍不可用。</summary>
    public static bool IsInitialUnavailableUnchanged(bool initialRegistered, HotkeyGesture? initialGesture, HotkeyGesture? currentGesture, bool probeAvailable) =>
        !initialRegistered
        && initialGesture is HotkeyGesture initial
        && currentGesture is HotkeyGesture current
        && current == initial
        && !probeAvailable;

    /// <summary>保存预处理（可选槽位）：旧槽位未注册成功、请求值未改变且探测仍不可用 → 自动留空禁用。</summary>
    public static bool ShouldAutoDisableUnavailableUnchanged(bool oldRegistered, HotkeyGesture? oldGesture, HotkeyGesture? requestedGesture, bool probeAvailable) =>
        !oldRegistered
        && oldGesture is HotkeyGesture old
        && requestedGesture is HotkeyGesture requested
        && requested == old
        && !probeAvailable;

    /// <summary>保存预处理（可选槽位）：旧槽位未注册成功且请求值已为空 → 视为自动禁用（留空并提示）。</summary>
    public static bool ShouldAutoDisableCleared(bool oldRegistered, HotkeyGesture? oldGesture, HotkeyGesture? requestedGesture) =>
        !oldRegistered && oldGesture is HotkeyGesture && requestedGesture is null;

    /// <summary>主热键：旧主热键未注册成功、请求值未改变且探测仍不可用 → 跳过注册（保留原值并提示）。</summary>
    public static bool ShouldSkipPrimaryRegistration(bool oldRegistered, HotkeyGesture oldGesture, HotkeyGesture? requestedGesture, bool probeAvailable) =>
        !oldRegistered
        && requestedGesture is HotkeyGesture requested
        && requested == oldGesture
        && !probeAvailable;
}
