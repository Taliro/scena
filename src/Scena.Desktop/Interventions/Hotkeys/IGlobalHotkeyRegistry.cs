using Microsoft.UI.Xaml;
using Scena.Workspaces.Interventions;

namespace Scena.Desktop.Interventions.Hotkeys;

public interface IGlobalHotkeyRegistry : IDisposable
{
    event EventHandler<GlobalHotkeyFiredEventArgs>? HotkeyFired;

    IReadOnlyCollection<KeyboardShortcut> RegisteredShortcuts { get; }

    void Attach(Window window);

    void Replace(IEnumerable<KeyboardShortcut> shortcuts);

    void Clear();
}
