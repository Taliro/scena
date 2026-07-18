using System.Diagnostics.CodeAnalysis;
using Scena.Desktop.Interventions.Runtime;
using Scena.Desktop.Shell.Status;
using Scena.Desktop.Workspace;
using Scena.Workflows.Identity;
using Scena.Workflows.Model;

namespace Scena.Desktop.Interventions.Coordination;

public sealed class InterventionCoordinator : IInterventionCoordinator, IDisposable
{
    private readonly IInterventionController _controller;
    private readonly WorkflowWorkspaceViewModel _workspace;
    private readonly ShellStatusViewModel _status;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _disposed;

    public InterventionCoordinator(
        IInterventionController controller,
        WorkflowWorkspaceViewModel workspace,
        ShellStatusViewModel status)
    {
        _controller = controller;
        _workspace = workspace;
        _status = status;
        _workspace.ActiveWorkflowChanged += OnActiveWorkflowChanged;
    }

    public async Task ToggleAsync(WorkflowRole role, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(role);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureActive(role.Id);
            InterventionToggleResult result = await _controller.ToggleAsync(role, cancellationToken);
            if (result.Outcome == InterventionToggleOutcome.Unavailable)
            {
                throw new InvalidOperationException(
                    $"Scena n’a pas trouvé la fenêtre de « {role.Name.Value} » après son lancement. " +
                    "Vérifiez l’exécutable et les critères de fenêtre du workspace.");
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await _controller.RestoreAllAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _workspace.ActiveWorkflowChanged -= OnActiveWorkflowChanged;
        _gate.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly", Justification = "The event boundary intentionally observes the asynchronous operation in its own handler.")]
    private async void OnActiveWorkflowChanged(Workflow workflow)
    {
        try
        {
            await _gate.WaitAsync();
            try
            {
                await _controller.CloseAllAsync();
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (Exception error)
        {
            _status.Report(error);
        }
    }

    private void EnsureActive(WorkflowRoleId roleId)
    {
        if (_workspace.ActiveWorkflow is not { } activeWorkflow ||
            !activeWorkflow.Roles.Any(role => role.Id == roleId && role.IsIntervention))
        {
            throw new InvalidOperationException("Cette intervention n’appartient plus au workspace actif.");
        }
    }
}
