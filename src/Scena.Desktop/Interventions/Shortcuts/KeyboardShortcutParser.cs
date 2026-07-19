using Scena.Workspaces.Interventions;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Interventions.Shortcuts;

public sealed class KeyboardShortcutParser : IKeyboardShortcutParser
{
    private readonly ITextLocalizer? _text;

    public KeyboardShortcutParser()
    {
    }

    public KeyboardShortcutParser(ITextLocalizer text)
    {
        _text = text;
    }

    public KeyboardShortcut Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        string[] parts = value.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            throw new ArgumentException(
                _text?["ShortcutKeyRequired"] ?? "The shortcut must contain a key.",
                nameof(value));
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
                _ => throw new ArgumentException(
                    _text?.Format("UnknownShortcutModifierFormat", modifier) ??
                    $"The '{modifier}' modifier is unknown.",
                    nameof(value)),
            };
        }

        return new KeyboardShortcut(modifiers, parts[^1]);
    }
}
