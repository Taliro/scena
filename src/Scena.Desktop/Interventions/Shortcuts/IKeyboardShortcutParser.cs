using Scena.Workspaces.Interventions;

namespace Scena.Desktop.Interventions.Shortcuts;

public interface IKeyboardShortcutParser
{
    KeyboardShortcut Parse(string value);
}
