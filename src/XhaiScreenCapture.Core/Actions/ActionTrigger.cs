using XhaiScreenCapture.Core.Ui;

namespace XhaiScreenCapture.Core.Actions;

/// <summary>v0.19 自定义命令触发时机：保存后（默认）/ 复制后 / 保存与复制后。</summary>
public enum CustomCommandTrigger
{
    AfterSave = 0,
    AfterCopy = 1,
    AfterSaveAndCopy = 2,
}

/// <summary>v0.19 图床上传自动时机：不自动（默认）/ 保存后 / 复制后 / 保存与复制后。</summary>
public enum ImageHostTrigger
{
    Never = 0,
    AfterSave = 1,
    AfterCopy = 2,
    AfterSaveAndCopy = 3,
}

/// <summary>真实输出事件类型：保存（非自动保存/非复制副作用）或复制（非保存时复制/非命令写入）。</summary>
public enum ActionEventKind
{
    Save = 0,
    Copy = 1,
}

/// <summary>v0.19 动作超时常量。</summary>
public static class ActionTimeouts
{
    public const int DefaultTimeoutSeconds = 30;
}

/// <summary>v0.19 触发时机解析/序列化/匹配（纯逻辑）。</summary>
public static class ActionTriggers
{
    public const string CustomSaveValue = "save";
    public const string CustomCopyValue = "copy";
    public const string CustomBothValue = "both";
    public const string ImageHostNeverValue = "never";

    public static bool TryParseCustomTrigger(string? value, out CustomCommandTrigger trigger)
    {
        trigger = CustomCommandTrigger.AfterSave;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case CustomSaveValue:
                trigger = CustomCommandTrigger.AfterSave;
                return true;
            case CustomCopyValue:
                trigger = CustomCommandTrigger.AfterCopy;
                return true;
            case CustomBothValue:
                trigger = CustomCommandTrigger.AfterSaveAndCopy;
                return true;
            default:
                return false;
        }
    }

    public static string ToSettingsValue(CustomCommandTrigger trigger) => trigger switch
    {
        CustomCommandTrigger.AfterSave => CustomSaveValue,
        CustomCommandTrigger.AfterCopy => CustomCopyValue,
        CustomCommandTrigger.AfterSaveAndCopy => CustomBothValue,
        _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "未知自定义命令触发时机。"),
    };

    public static string GetDisplayName(CustomCommandTrigger trigger) => trigger switch
    {
        CustomCommandTrigger.AfterSave => Loc.T("保存后"),
        CustomCommandTrigger.AfterCopy => Loc.T("复制后"),
        CustomCommandTrigger.AfterSaveAndCopy => Loc.T("保存与复制后"),
        _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "未知自定义命令触发时机。"),
    };

    public static bool TryParseImageHostTrigger(string? value, out ImageHostTrigger trigger)
    {
        trigger = ImageHostTrigger.Never;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case ImageHostNeverValue:
                trigger = ImageHostTrigger.Never;
                return true;
            case CustomSaveValue:
                trigger = ImageHostTrigger.AfterSave;
                return true;
            case CustomCopyValue:
                trigger = ImageHostTrigger.AfterCopy;
                return true;
            case CustomBothValue:
                trigger = ImageHostTrigger.AfterSaveAndCopy;
                return true;
            default:
                return false;
        }
    }

    public static string ToSettingsValue(ImageHostTrigger trigger) => trigger switch
    {
        ImageHostTrigger.Never => ImageHostNeverValue,
        ImageHostTrigger.AfterSave => CustomSaveValue,
        ImageHostTrigger.AfterCopy => CustomCopyValue,
        ImageHostTrigger.AfterSaveAndCopy => CustomBothValue,
        _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "未知图床上传时机。"),
    };

    public static string GetDisplayName(ImageHostTrigger trigger) => trigger switch
    {
        ImageHostTrigger.Never => Loc.T("不自动"),
        ImageHostTrigger.AfterSave => Loc.T("保存后"),
        ImageHostTrigger.AfterCopy => Loc.T("复制后"),
        ImageHostTrigger.AfterSaveAndCopy => Loc.T("保存与复制后"),
        _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "未知图床上传时机。"),
    };

    /// <summary>自定义命令在给定真实事件上是否应执行。</summary>
    public static bool ShouldRunOnCustom(CustomCommandTrigger trigger, ActionEventKind kind) => kind switch
    {
        ActionEventKind.Save => trigger is CustomCommandTrigger.AfterSave or CustomCommandTrigger.AfterSaveAndCopy,
        ActionEventKind.Copy => trigger is CustomCommandTrigger.AfterCopy or CustomCommandTrigger.AfterSaveAndCopy,
        _ => false,
    };

    /// <summary>图床上传在给定真实事件上是否应自动执行（Never 永不）。</summary>
    public static bool ShouldRunOnImageHost(ImageHostTrigger trigger, ActionEventKind kind) => kind switch
    {
        ActionEventKind.Save => trigger is ImageHostTrigger.AfterSave or ImageHostTrigger.AfterSaveAndCopy,
        ActionEventKind.Copy => trigger is ImageHostTrigger.AfterCopy or ImageHostTrigger.AfterSaveAndCopy,
        _ => false,
    };
}
