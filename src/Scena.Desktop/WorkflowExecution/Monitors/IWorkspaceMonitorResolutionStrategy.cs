using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkflowExecution.Resolution;
using Scena.Workflows.Identity;

namespace Scena.Desktop.WorkflowExecution.Monitors;

public interface IWorkspaceMonitorResolutionStrategy
{
    IReadOnlyDictionary<WorkflowRoleId, MonitorSnapshot> Resolve(
        IEnumerable<WorkflowWindowAssignment> assignments,
        IEnumerable<MonitorSnapshot> monitors);
}
