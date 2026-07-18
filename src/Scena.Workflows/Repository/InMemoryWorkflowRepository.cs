using Scena.Workflows.Identity;
using Scena.Workflows.Model;

namespace Scena.Workflows.Repository;

public sealed class InMemoryWorkflowRepository : IWorkflowRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<WorkflowId, Workflow> _workflows = [];

    public InMemoryWorkflowRepository(IEnumerable<Workflow>? workflows = null)
    {
        if (workflows is null)
        {
            return;
        }

        foreach (Workflow workflow in workflows)
        {
            if (!_workflows.TryAdd(workflow.Id, workflow))
            {
                throw new ArgumentException($"The workflow '{workflow.Id}' occurs more than once.", nameof(workflows));
            }
        }
    }

    public ValueTask<IReadOnlyList<Workflow>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            IReadOnlyList<Workflow> result = _workflows.Values
                .OrderBy(workflow => workflow.Name.Value, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(workflow => workflow.Id.Value)
                .ToArray();
            return ValueTask.FromResult(result);
        }
    }

    public ValueTask<Workflow?> FindAsync(WorkflowId id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _workflows.TryGetValue(id, out Workflow? workflow);
            return ValueTask.FromResult(workflow);
        }
    }

    public ValueTask SaveAsync(Workflow workflow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _workflows[workflow.Id] = workflow;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> DeleteAsync(WorkflowId id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return ValueTask.FromResult(_workflows.Remove(id));
        }
    }
}
