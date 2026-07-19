using System.Diagnostics.CodeAnalysis;
using Scena.Desktop.Interventions.Runtime;
using Scena.Desktop.Localization;
using Scena.Desktop.Shell.Status;
using Scena.Desktop.Workspaces;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Interventions.Coordination;

public sealed class InterventionCoordinator : IInterventionCoordinator, IDisposable
{
    private readonly IInterventionController _controller;
    private readonly WorkspaceViewModel _workspace;
    private readonly ShellStatusViewModel _status;
    private readonly ITextLocalizer _text;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _disposed;

    public InterventionCoordinator(
        IInterventionController controller,
        WorkspaceViewModel workspace,
        ShellStatusViewModel status,
        ITextLocalizer text)
    {
        _controller = controller;
        _workspace = workspace;
        _status = status;
        _text = text;
        _workspace.ActiveWorkspaceChanged += OnActiveWorkspaceChanged;
    }

    public async Task ToggleAsync(WorkspaceRole role, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync(role, _controller.ToggleAsync, cancellationToken);
    }

    public async Task ActivateAsync(WorkspaceRole role, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync(role, _controller.ActivateAsync, cancellationToken);
    }

    private async Task ExecuteAsync(
        WorkspaceRole role,
        Func<WorkspaceRole, CancellationToken, Task<InterventionToggleResult>> action,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);
        ArgumentNullException.ThrowIfNull(action);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureActive(role.Id);
            InterventionToggleResult result = await action(role, cancellationToken);
            if (result.Outcome == InterventionToggleOutcome.Unavailable)
            {
                throw new InvalidOperationException(
                    _text.Format("InterventionUnavailableFormat", role.Name.Value));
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

        _workspace.ActiveWorkspaceChanged -= OnActiveWorkspaceChanged;
        _gate.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly", Justification = "The event boundary intentionally observes the asynchronous operation in its own handler.")]
    private async void OnActiveWorkspaceChanged(Workspace workspace)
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

    private void EnsureActive(WorkspaceRoleId roleId)
    {
        if (_workspace.ActiveWorkspace is not { } activeWorkspace ||
            !activeWorkspace.Roles.Any(role => role.Id == roleId && role.IsIntervention))
        {
            throw new InvalidOperationException(_text["InterventionNotActive"]);
        }
    }
}
