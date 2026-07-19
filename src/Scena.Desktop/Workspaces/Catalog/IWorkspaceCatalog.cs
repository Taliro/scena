using System.Collections.ObjectModel;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces.Catalog;

public interface IWorkspaceCatalog
{
    event Action<Workspace>? ActiveWorkspaceChanged;

    ObservableCollection<WorkspaceTabViewModel> Workspaces { get; }

    Workspace? ActiveWorkspace { get; }

    Task InitializeAsync(CancellationToken cancellationToken = default);

    Workspace CreateDraft();

    Task AddAsync(Workspace workspace, CancellationToken cancellationToken = default);

    Task SaveActiveAsync(Workspace workspace, CancellationToken cancellationToken = default);

    Task<bool> DeleteActiveAsync(CancellationToken cancellationToken = default);
}
