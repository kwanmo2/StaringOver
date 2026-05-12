using System.Windows.Input;
using StaringOver.Models;
using StaringOver.Native;

namespace StaringOver.Services;

public static class HotkeyGesture
{
    private static readonly HashSet<Key> ModifierKeySet =
    [
        Key.LeftCtrl,
        Key.RightCtrl,
        Key.LeftAlt,
        Key.RightAlt,
        Key.LeftShift,
        Key.RightShift,
        Key.LWin,
        Key.RWin,
        Key.System
    ];

    public static bool TryCreateFromKeyEvent(System.Windows.Input.KeyEventArgs e, out uint modifiers, out uint virtualKey)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.ImeProcessed)
        {
            key = e.ImeProcessedKey;
        }

        modifiers = ToNativeModifiers(Keyboard.Modifiers);
        virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);

        return modifiers != 0 && virtualKey != 0 && !ModifierKeySet.Contains(key);
    }

    public static string Format(AppSettings settings)
    {
        if (!settings.HotkeyEnabled || !IsValid(settings.HotkeyModifiers, settings.HotkeyVirtualKey))
        {
            return "None";
        }

        return Format(settings.HotkeyModifiers, settings.HotkeyVirtualKey);
    }

    public static string Format(uint modifiers, uint virtualKey)
    {
        var parts = new List<string>();
        if ((modifiers & NativeMethods.MOD_CONTROL) != 0)
        {
            parts.Add("Ctrl");
        }
        if ((modifiers & NativeMethods.MOD_ALT) != 0)
        {
            parts.Add("Alt");
        }
        if ((modifiers & NativeMethods.MOD_SHIFT) != 0)
        {
            parts.Add("Shift");
        }
        if ((modifiers & NativeMethods.MOD_WIN) != 0)
        {
            parts.Add("Win");
        }

        parts.Add(FormatVirtualKey(virtualKey));
        return string.Join("+", parts);
    }

    public static bool IsValid(uint modifiers, uint virtualKey)
    {
        return modifiers != 0 && virtualKey != 0;
    }

    private static uint ToNativeModifiers(System.Windows.Input.ModifierKeys modifiers)
    {
        uint nativeModifiers = 0;
        if ((modifiers & System.Windows.Input.ModifierKeys.Control) != 0)
        {
            nativeModifiers |= NativeMethods.MOD_CONTROL;
        }
        if ((modifiers & System.Windows.Input.ModifierKeys.Alt) != 0)
        {
            nativeModifiers |= NativeMethods.MOD_ALT;
        }
        if ((modifiers & System.Windows.Input.ModifierKeys.Shift) != 0)
        {
            nativeModifiers |= NativeMethods.MOD_SHIFT;
        }
        if ((modifiers & System.Windows.Input.ModifierKeys.Windows) != 0)
        {
            nativeModifiers |= NativeMethods.MOD_WIN;
        }

        return nativeModifiers;
    }

    private static string FormatVirtualKey(uint virtualKey)
    {
        var key = KeyInterop.KeyFromVirtualKey((int)virtualKey);
        return key switch
        {
            >= Key.D0 and <= Key.D9 => key.ToString()[1..],
            >= Key.NumPad0 and <= Key.NumPad9 => "Num " + key.ToString()[^1],
            _ => key.ToString().Replace("Oem", string.Empty, StringComparison.Ordinal)
        };
    }
}
