using Scena.Workflows.Interventions;

namespace Scena.Desktop.Interventions.Shortcuts;

public interface IKeyboardShortcutParser
{
    KeyboardShortcut Parse(string value);
}
