using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkspaceExecution.Resolution;
using Scena.Workspaces.Identity;

namespace Scena.Desktop.WorkspaceExecution.Monitors;

public interface IWorkspaceMonitorResolutionStrategy
{
    IReadOnlyDictionary<WorkspaceRoleId, MonitorSnapshot> Resolve(
        IEnumerable<WorkspaceWindowAssignment> assignments,
        IEnumerable<MonitorSnapshot> monitors);
}
