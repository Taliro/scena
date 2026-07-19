using Scena.AgentControl.Snapshots;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Discovery.Monitors;

public sealed class MonitorPresentationMapper(ITextLocalizer text) : IMonitorPresentationMapper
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

    private string CreateDisplayName(MonitorSnapshot monitor, int index)
    {
        string device = monitor.DeviceName.Replace(@"\.\", string.Empty, StringComparison.Ordinal);
        return monitor.IsPrimary
            ? text.Format("PrimaryMonitorFormat", device)
            : text.Format("MonitorFormat", index + 1, device);
    }
}
