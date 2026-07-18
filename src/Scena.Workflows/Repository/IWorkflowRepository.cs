using Scena.Workflows.Identity;
using Scena.Workflows.Model;

namespace Scena.Workflows.Repository;

public interface IWorkflowRepository
{
    ValueTask<IReadOnlyList<Workflow>> ListAsync(CancellationToken cancellationToken = default);

    ValueTask<Workflow?> FindAsync(WorkflowId id, CancellationToken cancellationToken = default);

    ValueTask SaveAsync(Workflow workflow, CancellationToken cancellationToken = default);

    ValueTask<bool> DeleteAsync(WorkflowId id, CancellationToken cancellationToken = default);
}
