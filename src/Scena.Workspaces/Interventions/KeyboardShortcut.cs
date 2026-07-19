namespace Scena.Workspaces.Interventions;

public sealed record KeyboardShortcut
{
    public KeyboardShortcut(ShortcutModifiers modifiers, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (key.Contains('+', StringComparison.Ordinal))
        {
            throw new ArgumentException("A shortcut key cannot contain the '+' separator.", nameof(key));
        }

        Modifiers = modifiers;
        Key = key.Trim().ToUpperInvariant();
    }

    public ShortcutModifiers Modifiers { get; }

    public string Key { get; }

    public override string ToString()
    {
        List<string> parts = [];
        AddModifier(parts, ShortcutModifiers.Control, "Ctrl");
        AddModifier(parts, ShortcutModifiers.Alt, "Alt");
        AddModifier(parts, ShortcutModifiers.Shift, "Shift");
        AddModifier(parts, ShortcutModifiers.Windows, "Win");
        parts.Add(Key);
        return string.Join('+', parts);
    }

    private void AddModifier(List<string> parts, ShortcutModifiers modifier, string displayName)
    {
        if (Modifiers.HasFlag(modifier))
        {
            parts.Add(displayName);
        }
    }
}
