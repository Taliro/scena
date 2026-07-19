using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Workspaces.Identity;

namespace Scena.Desktop.WorkspaceExecution.Transitions;

public interface IWorkspaceWindowTransition
{
    Task PrepareAsync(
        WorkspaceId workspaceId,
        CancellationToken cancellationToken = default);

    Task CancelPreparationAsync(CancellationToken cancellationToken = default);

    Task SwitchAsync(
        WorkspaceId workspaceId,
        IReadOnlyList<WorkspaceMoveTarget> targets,
        CancellationToken cancellationToken = default);

    Task RestoreAllAsync(CancellationToken cancellationToken = default);
}
