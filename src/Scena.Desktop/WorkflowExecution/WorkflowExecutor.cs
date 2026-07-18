using Scena.AgentControl.Client;
using Scena.Desktop.WorkflowExecution.Planning;
using Scena.Desktop.WorkflowExecution.Resolution;
using Scena.Workflows.Model;

namespace Scena.Desktop.WorkflowExecution;

public sealed class WorkflowExecutor(
    IDesktopSnapshotReader snapshotReader,
    IWorkflowWindowResolver windowResolver,
    IWorkflowExecutionPlanner executionPlanner,
    IWindowMover windowMover) : IWorkflowExecutor
{
    public async Task<WorkflowExecutionResult> ApplyAsync(
        Workflow workflow,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflow);

        WorkflowRole[] persistentRoles = workflow.Roles
            .Where(role => !role.IsIntervention)
            .ToArray();
        if (persistentRoles.Length == 0)
        {
            return new WorkflowExecutionResult([], []);
        }

        var initialSnapshot = await snapshotReader
            .GetSnapshotAsync(cancellationToken)
            .ConfigureAwait(false);
        WorkflowWindowResolution resolution = await windowResolver
            .ResolveAsync(persistentRoles, initialSnapshot, cancellationToken)
            .ConfigureAwait(false);
        WorkflowExecutionPlan plan = executionPlanner.Create(resolution);

        WorkflowMoveTarget[] appliedTargets = [];
        if (plan.Targets.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var movementBatch = await windowMover
                .MoveWindowsAsync(
                    plan.Targets
                        .Select(target => new WindowMoveRequest(target.Handle, target.Bounds))
                        .ToArray(),
                    cancellationToken)
                .ConfigureAwait(false);

            HashSet<string> movedHandles = movementBatch.Movements
                .Select(movement => movement.Handle)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            appliedTargets = plan.Targets
                .Where(target => movedHandles.Contains(target.Handle))
                .ToArray();
        }

        return new WorkflowExecutionResult(appliedTargets, plan.MissingRoles);
    }
}
