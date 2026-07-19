using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Scena.Desktop.Interventions.Hotkeys.Mapping;
using Scena.Workspaces.Interventions;
using Windows.System;
using Windows.UI.Core;

namespace Scena.Desktop.Shell.Shortcuts;

public sealed class WindowsShortcutRecorder(IShortcutKeyMapper keyMapper) : IShortcutRecorder
{
    public bool TryCapture(KeyRoutedEventArgs args, out string shortcut)
    {
        ArgumentNullException.ThrowIfNull(args);
        shortcut = string.Empty;
        if (IsModifier(args.Key))
        {
            return false;
        }

        string key = GetKeyName(args.Key);
        if (!keyMapper.TryMap(key, out _))
        {
            return false;
        }

        ShortcutModifiers modifiers = ShortcutModifiers.None;
        AddModifier(ref modifiers, ShortcutModifiers.Control, VirtualKey.Control);
        AddModifier(ref modifiers, ShortcutModifiers.Alt, VirtualKey.Menu);
        AddModifier(ref modifiers, ShortcutModifiers.Shift, VirtualKey.Shift);
        if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows))
        {
            modifiers |= ShortcutModifiers.Windows;
        }

        shortcut = new KeyboardShortcut(modifiers, key).ToString();
        return true;
    }

    private static void AddModifier(
        ref ShortcutModifiers modifiers,
        ShortcutModifiers modifier,
        VirtualKey key)
    {
        if (IsDown(key))
        {
            modifiers |= modifier;
        }
    }

    private static bool IsDown(VirtualKey key)
    {
        CoreVirtualKeyStates state = InputKeyboardSource.GetKeyStateForCurrentThread(key);
        return (state & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;
    }

    private static bool IsModifier(VirtualKey key) => key is
        VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl or
        VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu or
        VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift or
        VirtualKey.LeftWindows or VirtualKey.RightWindows;

    private static string GetKeyName(VirtualKey key)
    {
        int value = (int)key;
        if (value is >= 0x30 and <= 0x39 || value is >= 0x41 and <= 0x5A)
        {
            return ((char)value).ToString();
        }

        if (value is >= 0x60 and <= 0x69)
        {
            return $"NUMPAD{value - 0x60}";
        }

        if (value is >= 0x70 and <= 0x87)
        {
            return $"F{value - 0x6F}";
        }

        return key.ToString();
    }
}
