using Scena.Workspaces.Interventions;

namespace Scena.Desktop.Interventions.Hotkeys;

public sealed class GlobalHotkeyFiredEventArgs(KeyboardShortcut shortcut) : EventArgs
{
    public KeyboardShortcut Shortcut { get; } = shortcut ?? throw new ArgumentNullException(nameof(shortcut));
}
