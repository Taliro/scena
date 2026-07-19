using Scena.Layouts.Presets;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.Workspaces.LayoutPresets;

public static class WorkspaceLayoutPreset
{
    public static LayoutPresetKind Parse(string slot, SplitOrientation fallbackOrientation)
    {
        if (Enum.TryParse(slot, ignoreCase: true, out LayoutPresetKind preset))
        {
            return preset;
        }

        return fallbackOrientation == SplitOrientation.Horizontal
            ? LayoutPresetKind.Columns
            : LayoutPresetKind.Rows;
    }

    public static string ToSlot(LayoutPresetKind preset) => preset.ToString().ToLowerInvariant();
}
