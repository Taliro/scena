using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkspaceExecution.Resolution;

namespace Scena.Desktop.WorkspaceExecution.Projection;

public interface IWorkspaceBoundsProjector
{
    IReadOnlyList<WindowBounds> Project(
        IReadOnlyList<WorkspaceWindowAssignment> assignments,
        WindowBounds workArea);
}
