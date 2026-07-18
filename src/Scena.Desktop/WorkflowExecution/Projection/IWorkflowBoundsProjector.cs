using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkflowExecution.Resolution;

namespace Scena.Desktop.WorkflowExecution.Projection;

public interface IWorkflowBoundsProjector
{
    IReadOnlyList<WindowBounds> Project(
        IReadOnlyList<WorkflowWindowAssignment> assignments,
        WindowBounds workArea);
}
