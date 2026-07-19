using Scena.Workspaces.Model;

namespace Scena.Desktop.WorkspaceExecution;

public interface IWorkspaceExecutor
{
    Task<WorkspaceExecutionResult> ApplyAsync(
        Workspace workspace,
        CancellationToken cancellationToken = default);
}
