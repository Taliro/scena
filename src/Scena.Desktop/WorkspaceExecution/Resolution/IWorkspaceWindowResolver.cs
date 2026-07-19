using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Model;

namespace Scena.Desktop.WorkspaceExecution.Resolution;

public interface IWorkspaceWindowResolver
{
    Task<WorkspaceWindowResolution> ResolveAsync(
        IReadOnlyList<WorkspaceRole> roles,
        DesktopSnapshot initialSnapshot,
        CancellationToken cancellationToken = default);
}
