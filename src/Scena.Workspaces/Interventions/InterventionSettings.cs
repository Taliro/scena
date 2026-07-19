namespace Scena.Workspaces.Interventions;

public sealed record InterventionSettings(KeyboardShortcut Shortcut)
{
    public KeyboardShortcut Shortcut { get; } =
        Shortcut ?? throw new ArgumentNullException(nameof(Shortcut));
}
