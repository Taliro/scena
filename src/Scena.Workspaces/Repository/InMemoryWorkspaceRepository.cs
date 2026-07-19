using Scena.Workspaces.Identity;
using Scena.Workspaces.Model;

namespace Scena.Workspaces.Repository;

public sealed class InMemoryWorkspaceRepository : IWorkspaceRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<WorkspaceId, Workspace> _workspaces = [];

    public InMemoryWorkspaceRepository(IEnumerable<Workspace>? workspaces = null)
    {
        if (workspaces is null)
        {
            return;
        }

        foreach (Workspace workspace in workspaces)
        {
            if (!_workspaces.TryAdd(workspace.Id, workspace))
            {
                throw new ArgumentException($"The workspace '{workspace.Id}' occurs more than once.", nameof(workspaces));
            }
        }
    }

    public ValueTask<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            IReadOnlyList<Workspace> result = _workspaces.Values
                .OrderBy(workspace => workspace.Name.Value, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(workspace => workspace.Id.Value)
                .ToArray();
            return ValueTask.FromResult(result);
        }
    }

    public ValueTask<Workspace?> FindAsync(WorkspaceId id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _workspaces.TryGetValue(id, out Workspace? workspace);
            return ValueTask.FromResult(workspace);
        }
    }

    public ValueTask SaveAsync(Workspace workspace, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _workspaces[workspace.Id] = workspace;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> DeleteAsync(WorkspaceId id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return ValueTask.FromResult(_workspaces.Remove(id));
        }
    }
}
