namespace Scena.Desktop.Interventions.Hotkeys.Mapping;

public interface IShortcutKeyMapper
{
    bool TryMap(string? key, out uint virtualKey);
}
