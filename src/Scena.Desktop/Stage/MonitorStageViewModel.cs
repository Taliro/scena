using Scena.Layouts.Model;

namespace Scena.Desktop.Stage;

public sealed class MonitorStageViewModel(
    MonitorSlot slot,
    string displayName,
    IReadOnlyList<WindowTileViewModel> windows)
{
    public MonitorSlot Slot { get; } = slot;

    public string DisplayName { get; } = displayName;

    public IReadOnlyList<WindowTileViewModel> Windows { get; } = windows;
}

