using Scena.Workflows.Interventions;

namespace Scena.Desktop.Interventions.Shortcuts;

public sealed class KeyboardShortcutParser : IKeyboardShortcutParser
{
    public KeyboardShortcut Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        string[] parts = value.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            throw new ArgumentException("Le raccourci doit contenir une touche.", nameof(value));
        }

        ShortcutModifiers modifiers = ShortcutModifiers.None;
        foreach (string modifier in parts[..^1])
        {
            modifiers |= modifier.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => ShortcutModifiers.Control,
                "ALT" => ShortcutModifiers.Alt,
                "SHIFT" or "MAJ" => ShortcutModifiers.Shift,
                "WIN" or "WINDOWS" => ShortcutModifiers.Windows,
                _ => throw new ArgumentException($"Le modificateur '{modifier}' est inconnu.", nameof(value)),
            };
        }

        return new KeyboardShortcut(modifiers, parts[^1]);
    }
}
