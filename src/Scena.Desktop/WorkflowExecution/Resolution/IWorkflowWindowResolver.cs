using Scena.AgentControl.Snapshots;
using Scena.Workflows.Model;

namespace Scena.Desktop.WorkflowExecution.Resolution;

public interface IWorkflowWindowResolver
{
    Task<WorkflowWindowResolution> ResolveAsync(
        IReadOnlyList<WorkflowRole> roles,
        DesktopSnapshot initialSnapshot,
        CancellationToken cancellationToken = default);
}
