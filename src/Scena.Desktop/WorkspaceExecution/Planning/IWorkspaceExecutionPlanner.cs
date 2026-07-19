using Scena.Desktop.WorkspaceExecution.Resolution;

namespace Scena.Desktop.WorkspaceExecution.Planning;

public interface IWorkspaceExecutionPlanner
{
    WorkspaceExecutionPlan Create(WorkspaceWindowResolution resolution);
}
