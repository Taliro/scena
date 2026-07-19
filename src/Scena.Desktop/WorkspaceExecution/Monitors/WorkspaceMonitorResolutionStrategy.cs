using Scena.AgentControl.Snapshots;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.WorkspaceExecution.Resolution;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.WorkspaceExecution.Monitors;

public sealed class WorkspaceMonitorResolutionStrategy(
    IMonitorResolutionStrategy monitorResolution,
    IDiagnosticLogger? diagnosticLogger = null) : IWorkspaceMonitorResolutionStrategy
{
    private readonly IDiagnosticLogger _log = diagnosticLogger ?? NullDiagnosticLogger.Instance;

    public IReadOnlyDictionary<WorkspaceRoleId, MonitorSnapshot> Resolve(
        IEnumerable<WorkspaceWindowAssignment> assignments,
        IEnumerable<MonitorSnapshot> monitors)
    {
        WorkspaceWindowAssignment[] roles = assignments.ToArray();
        MonitorSnapshot[] available = monitors
            .OrderByDescending(monitor => monitor.IsPrimary)
            .ThenBy(monitor => monitor.Bounds.Left)
            .ThenBy(monitor => monitor.Bounds.Top)
            .ToArray();
        Dictionary<string, MonitorSnapshot> targets = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> occupiedMonitorIds = new(StringComparer.OrdinalIgnoreCase);
        string[] requestedTargets = roles
            .Select(assignment => assignment.Role.Placement.Monitor.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (string target in requestedTargets)
        {
            MonitorSnapshot? monitor = monitorResolution.Resolve(new MonitorTarget(target), available);
            if (monitor is null)
            {
                continue;
            }

            targets[target] = monitor;
            occupiedMonitorIds.Add(monitor.Id);
        }

        foreach (string staleTarget in requestedTargets.Where(target => !targets.ContainsKey(target)))
        {
            MonitorSnapshot? fallback = available.FirstOrDefault(monitor =>
                                            !occupiedMonitorIds.Contains(monitor.Id)) ??
                                        available.FirstOrDefault(monitor => monitor.IsPrimary) ??
                                        available.FirstOrDefault();
            if (fallback is null)
            {
                continue;
            }

            targets[staleTarget] = fallback;
            occupiedMonitorIds.Add(fallback.Id);
            _log.Warning(
                $"Stale monitor target remapped. Stored=\"{staleTarget}\"; " +
                $"resolved=\"{fallback.DeviceName}\"; id={fallback.Id}.");
        }

        return roles
            .Where(assignment => targets.ContainsKey(assignment.Role.Placement.Monitor.Value))
            .ToDictionary(
                assignment => assignment.Role.Id,
                assignment => targets[assignment.Role.Placement.Monitor.Value]);
    }
}
