using Scena.AgentControl.Client;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.WorkflowExecution.Planning;
using Scena.Desktop.WorkflowExecution.Resolution;
using Scena.Workflows.Model;

namespace Scena.Desktop.WorkflowExecution;

public sealed class WorkflowExecutor(
    IDesktopSnapshotReader snapshotReader,
    IWorkflowWindowResolver windowResolver,
    IWorkflowExecutionPlanner executionPlanner,
    IWindowMover windowMover,
    IDiagnosticLogger? diagnosticLogger = null) : IWorkflowExecutor
{
    private readonly IDiagnosticLogger _log = diagnosticLogger ?? NullDiagnosticLogger.Instance;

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
        foreach (WorkflowMoveTarget target in plan.Targets)
        {
            _log.Info(
                $"Workspace move planned. Role=\"{target.RoleName}\"; handle={target.Handle}; " +
                $"bounds=({target.Bounds.Left},{target.Bounds.Top},{target.Bounds.Width},{target.Bounds.Height}).");
        }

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
            _log.Info(
                $"Workspace movement batch completed. Requested={plan.Targets.Count}; " +
                $"confirmed={appliedTargets.Length}.");
        }

        return new WorkflowExecutionResult(appliedTargets, plan.MissingRoles);
    }
}
