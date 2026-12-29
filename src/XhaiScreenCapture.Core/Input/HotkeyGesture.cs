using System.Globalization;
using XhaiScreenCapture.Core.Ui;
using System.Text;

namespace XhaiScreenCapture.Core.Input;

/// <summary>修饰键位掩码，数值与 Win32 RegisterHotKey 的 MOD_* 常量一致。</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Windows = 0x0008,
}

/// <summary>
/// 全局热键描述。支持形如 "Alt+A"、"Ctrl+Shift+F1"、"Ctrl+Alt+P" 的文本；
/// 默认 Alt+A，可通过命令行 --hotkey 或 settings.json 配置。
/// </summary>
public readonly record struct HotkeyGesture(HotkeyModifiers Modifiers, int VirtualKey)
{
    /// <summary>RegisterHotKey 的 MOD_NOREPEAT 标志，防止长按连续触发。</summary>
    public const int NoRepeatFlag = 0x4000;

    public static HotkeyGesture Default { get; } = new(HotkeyModifiers.Alt, 0x41); // Alt+A

    /// <summary>传给 RegisterHotKey 的 fsModifiers（始终附带 MOD_NOREPEAT）。</summary>
    public int ToWin32Modifiers() => (int)Modifiers | NoRepeatFlag;

    public string ToDisplayString()
    {
        var sb = new StringBuilder();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) sb.Append("Ctrl+");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) sb.Append("Alt+");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) sb.Append("Shift+");
        if (Modifiers.HasFlag(HotkeyModifiers.Windows)) sb.Append("Win+");
        sb.Append(VirtualKeyToDisplayName(VirtualKey));
        return sb.ToString();
    }

    public override string ToString() => ToDisplayString();

    public static bool TryParse(string? text, out HotkeyGesture gesture, out string error)
    {
        gesture = Default;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = Loc.T("热键文本为空。");
            return false;
        }

        string[] parts = text.Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length == 0 || parts.Any(string.IsNullOrEmpty))
        {
            error = Loc.F($"热键格式无效：{text}（示例：Alt+A、Ctrl+Shift+F1）。");
            return false;
        }

        HotkeyModifiers modifiers = HotkeyModifiers.None;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (!TryParseModifier(parts[i], out var modifier))
            {
                error = Loc.F($"无法识别的修饰键：{parts[i]}。");
                return false;
            }

            if (modifiers.HasFlag(modifier))
            {
                error = Loc.F($"修饰键重复：{parts[i]}。");
                return false;
            }

            modifiers |= modifier;
        }

        string keyToken = parts[^1];
        if (TryParseModifier(keyToken, out _))
        {
            error = Loc.T("缺少主键（例如 A、F1）。");
            return false;
        }

        if (!TryParseVirtualKey(keyToken, out int vk))
        {
            error = Loc.F($"无法识别的主键：{keyToken}。");
            return false;
        }

        return TryFromVirtualKey(modifiers, vk, out gesture, out error);
    }

    /// <summary>
    /// 由修饰键与 Win32 虚拟键码构造热键（供设置页“录制热键”使用），校验规则与 TryParse 完全一致：
    /// 仅允许支持的键；字母/数字等普通键必须搭配至少一个修饰键；F1–F24 与 PrintScreen 可单独使用。
    /// </summary>
    public static bool TryFromVirtualKey(HotkeyModifiers modifiers, int virtualKey, out HotkeyGesture gesture, out string error)
    {
        gesture = Default;
        error = string.Empty;

        const HotkeyModifiers allModifiers = HotkeyModifiers.Alt | HotkeyModifiers.Control | HotkeyModifiers.Shift | HotkeyModifiers.Windows;
        if ((modifiers & ~allModifiers) != 0)
        {
            error = Loc.T("包含未知的修饰键。");
            return false;
        }

        if (!IsSupportedVirtualKey(virtualKey))
        {
            error = Loc.F($"不支持的主键：{VirtualKeyToDisplayName(virtualKey)}。");
            return false;
        }

        bool standaloneAllowed = virtualKey == 0x2C || (virtualKey >= 0x70 && virtualKey <= 0x87);
        if (modifiers == HotkeyModifiers.None && !standaloneAllowed)
        {
            error = Loc.T("全局热键至少需要一个修饰键（Ctrl/Alt/Shift/Win）。");
            return false;
        }

        gesture = new HotkeyGesture(modifiers, virtualKey);
        return true;
    }

    public static bool TryParseModifier(string token, out HotkeyModifiers modifier)
    {
        switch (token.Trim().ToLowerInvariant())
        {
            case "alt":
                modifier = HotkeyModifiers.Alt;
                return true;
            case "ctrl":
            case "control":
                modifier = HotkeyModifiers.Control;
                return true;
            case "shift":
                modifier = HotkeyModifiers.Shift;
                return true;
            case "win":
            case "windows":
            case "super":
                modifier = HotkeyModifiers.Windows;
                return true;
            default:
                modifier = HotkeyModifiers.None;
                return false;
        }
    }

    private static bool IsSupportedVirtualKey(int vk) =>
        (vk is >= 0x41 and <= 0x5A) ||
        (vk is >= 0x30 and <= 0x39) ||
        (vk is >= 0x70 and <= 0x87) ||
        vk is 0x2C or 0x2D or 0x2E or 0x24 or 0x23 or 0x21 or 0x22 or 0x20 or 0x13 or 0x26 or 0x28 or 0x25 or 0x27;

    private static bool TryParseVirtualKey(string token, out int vk)
    {
        vk = 0;
        string upper = token.Trim().ToUpperInvariant();

        if (upper.Length == 1)
        {
            char c = upper[0];
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                vk = c;
                return true;
            }
        }

        if (upper.Length is 2 or 3 && upper[0] == 'F' &&
            int.TryParse(upper.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int fn) &&
            fn is >= 1 and <= 24)
        {
            vk = 0x70 + (fn - 1);
            return true;
        }

        int? named = upper switch
        {
            "PRINTSCREEN" or "PRTSC" or "PRTSCN" => 0x2C,
            "INSERT" or "INS" => 0x2D,
            "DELETE" or "DEL" => 0x2E,
            "HOME" => 0x24,
            "END" => 0x23,
            "PAGEUP" or "PGUP" => 0x21,
            "PAGEDOWN" or "PGDN" => 0x22,
            "SPACE" => 0x20,
            "PAUSE" or "BREAK" => 0x13,
            "UP" => 0x26,
            "DOWN" => 0x28,
            "LEFT" => 0x25,
            "RIGHT" => 0x27,
            _ => null,
        };

        if (named is int value)
        {
            vk = value;
            return true;
        }

        return false;
    }

    private static string VirtualKeyToDisplayName(int vk)
    {
        if (vk is >= 0x41 and <= 0x5A or >= 0x30 and <= 0x39)
        {
            return ((char)vk).ToString();
        }

        if (vk is >= 0x70 and <= 0x87)
        {
            return "F" + (vk - 0x70 + 1);
        }

        return vk switch
        {
            0x2C => "PrintScreen",
            0x2D => "Insert",
            0x2E => "Delete",
            0x24 => "Home",
            0x23 => "End",
            0x21 => "PageUp",
            0x22 => "PageDown",
            0x20 => "Space",
            0x13 => "Pause",
            0x26 => "Up",
            0x28 => "Down",
            0x25 => "Left",
            0x27 => "Right",
            _ => $"VK_{vk:X2}",
        };
    }
}
