namespace Scena.Workflows.Interventions;

public sealed record InterventionSettings(KeyboardShortcut Shortcut)
{
    public KeyboardShortcut Shortcut { get; } =
        Shortcut ?? throw new ArgumentNullException(nameof(Shortcut));
}
