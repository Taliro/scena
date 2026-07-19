using Scena.Workspaces.Identity;
using Scena.Workspaces.Model;

namespace Scena.Workspaces.Repository;

public interface IWorkspaceRepository
{
    ValueTask<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken = default);

    ValueTask<Workspace?> FindAsync(WorkspaceId id, CancellationToken cancellationToken = default);

    ValueTask SaveAsync(Workspace workspace, CancellationToken cancellationToken = default);

    ValueTask<bool> DeleteAsync(WorkspaceId id, CancellationToken cancellationToken = default);
}
