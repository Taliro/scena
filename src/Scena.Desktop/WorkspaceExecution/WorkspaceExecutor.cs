using Scena.AgentControl.Client;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Desktop.WorkspaceExecution.Resolution;
using Scena.Workspaces.Model;

namespace Scena.Desktop.WorkspaceExecution;

public sealed class WorkspaceExecutor(
    IDesktopSnapshotReader snapshotReader,
    IWorkspaceWindowResolver windowResolver,
    IWorkspaceExecutionPlanner executionPlanner,
    IWindowMover windowMover,
    IDiagnosticLogger? diagnosticLogger = null) : IWorkspaceExecutor
{
    private readonly IDiagnosticLogger _log = diagnosticLogger ?? NullDiagnosticLogger.Instance;

    public async Task<WorkspaceExecutionResult> ApplyAsync(
        Workspace workspace,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        WorkspaceRole[] persistentRoles = workspace.Roles
            .Where(role => !role.IsIntervention)
            .ToArray();
        if (persistentRoles.Length == 0)
        {
            return new WorkspaceExecutionResult([], []);
        }

        var initialSnapshot = await snapshotReader
            .GetSnapshotAsync(cancellationToken)
            .ConfigureAwait(false);
        WorkspaceWindowResolution resolution = await windowResolver
            .ResolveAsync(persistentRoles, initialSnapshot, cancellationToken)
            .ConfigureAwait(false);
        WorkspaceExecutionPlan plan = executionPlanner.Create(resolution);
        foreach (WorkspaceMoveTarget target in plan.Targets)
        {
            _log.Info(
                $"Workspace move planned. Role=\"{target.RoleName}\"; handle={target.Handle}; " +
                $"bounds=({target.Bounds.Left},{target.Bounds.Top},{target.Bounds.Width},{target.Bounds.Height}).");
        }

        WorkspaceMoveTarget[] appliedTargets = [];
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

        return new WorkspaceExecutionResult(appliedTargets, plan.MissingRoles);
    }
}
