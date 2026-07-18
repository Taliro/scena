using Scena.Desktop.WorkflowExecution.Resolution;

namespace Scena.Desktop.WorkflowExecution.Planning;

public interface IWorkflowExecutionPlanner
{
    WorkflowExecutionPlan Create(WorkflowWindowResolution resolution);
}
