using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.Discovery.Monitors;

public sealed class MonitorPresentationMapper : IMonitorPresentationMapper
{
    public IReadOnlyList<ObservedMonitorViewModel> Map(IEnumerable<MonitorSnapshot> monitors)
    {
        ArgumentNullException.ThrowIfNull(monitors);
        return monitors
            .OrderByDescending(monitor => monitor.IsPrimary)
            .ThenBy(monitor => monitor.Bounds.Left)
            .ThenBy(monitor => monitor.Bounds.Top)
            .ThenBy(monitor => monitor.DeviceName, StringComparer.OrdinalIgnoreCase)
            .Select((monitor, index) => new ObservedMonitorViewModel(
                monitor.Id,
                monitor.DeviceName,
                CreateDisplayName(monitor, index),
                monitor.IsPrimary,
                index))
            .ToArray();
    }

    private static string CreateDisplayName(MonitorSnapshot monitor, int index)
    {
        string device = monitor.DeviceName.Replace(@"\.\", string.Empty, StringComparison.Ordinal);
        return monitor.IsPrimary
            ? $"Écran principal · {device}"
            : $"Écran {index + 1} · {device}";
    }
}
