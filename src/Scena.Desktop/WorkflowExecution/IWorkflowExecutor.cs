using Scena.Workflows.Model;

namespace Scena.Desktop.WorkflowExecution;

public interface IWorkflowExecutor
{
    Task<WorkflowExecutionResult> ApplyAsync(
        Workflow workflow,
        CancellationToken cancellationToken = default);
}
