using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.WorkspaceExecution.Monitors;

public sealed class MonitorResolutionStrategy : IMonitorResolutionStrategy
{
    public MonitorSnapshot? Resolve(MonitorTarget target, IEnumerable<MonitorSnapshot> monitors)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target.Value);
        ArgumentNullException.ThrowIfNull(monitors);

        MonitorSnapshot[] available = monitors.ToArray();
        MonitorSnapshot? exactMatch = available.FirstOrDefault(monitor =>
            string.Equals(monitor.Id, target.Value, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(monitor.DeviceName, target.Value, StringComparison.OrdinalIgnoreCase));
        if (exactMatch is not null)
        {
            return exactMatch;
        }

        MonitorSnapshot[] ordered = available
            .OrderByDescending(monitor => monitor.IsPrimary)
            .ThenBy(monitor => monitor.Bounds.Left)
            .ThenBy(monitor => monitor.Bounds.Top)
            .ThenBy(monitor => monitor.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return target.Value switch
        {
            "primary" => available.FirstOrDefault(monitor => monitor.IsPrimary) ?? ordered.FirstOrDefault(),
            "secondary" => ResolveOrdinalOrClosest(ordered, 1),
            "tertiary" => ResolveOrdinalOrClosest(ordered, 2),
            _ => null,
        };
    }

    private static MonitorSnapshot? ResolveOrdinalOrClosest(
        MonitorSnapshot[] orderedMonitors,
        int requestedIndex) => orderedMonitors.Length == 0
            ? null
            : orderedMonitors[Math.Min(requestedIndex, orderedMonitors.Length - 1)];
}
