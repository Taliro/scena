using System.Collections.ObjectModel;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace.Catalog;

public interface IWorkflowCatalog
{
    event Action<Workflow>? ActiveWorkflowChanged;

    ObservableCollection<WorkflowTabViewModel> Workflows { get; }

    Workflow? ActiveWorkflow { get; }

    Task InitializeAsync(CancellationToken cancellationToken = default);

    Workflow CreateDraft();

    Task AddAsync(Workflow workflow, CancellationToken cancellationToken = default);

    Task SaveActiveAsync(Workflow workflow, CancellationToken cancellationToken = default);

    Task<bool> DeleteActiveAsync(CancellationToken cancellationToken = default);
}
