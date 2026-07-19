using Scena.Desktop.WorkflowExecution.Planning;
using Scena.Workflows.Identity;

namespace Scena.Desktop.WorkflowExecution.Transitions;

public interface IWorkspaceWindowTransition
{
    Task PrepareAsync(
        WorkflowId workspaceId,
        CancellationToken cancellationToken = default);

    Task CancelPreparationAsync(CancellationToken cancellationToken = default);

    Task SwitchAsync(
        WorkflowId workspaceId,
        IReadOnlyList<WorkflowMoveTarget> targets,
        CancellationToken cancellationToken = default);

    Task RestoreAllAsync(CancellationToken cancellationToken = default);
}
