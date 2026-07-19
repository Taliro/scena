using Scena.AgentControl.Client;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Workspaces.Identity;

namespace Scena.Desktop.WorkspaceExecution.Transitions;

public sealed class ExclusiveWorkspaceWindowTransition(
    IWindowVisibility windowVisibility,
    IWindowActivator windowActivator,
    IWorkspaceWindowFocus windowFocus,
    IDiagnosticLogger log) : IWorkspaceWindowTransition, IDisposable
{
    private readonly HashSet<string> _activeHandles = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _hiddenHandles = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _preparedHandles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<WorkspaceId, HashSet<string>> _workspaceHandles = [];
    private readonly SemaphoreSlim _gate = new(1, 1);
    private WorkspaceId? _activeWorkspaceId;

    public async Task PrepareAsync(
        WorkspaceId workspaceId,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await HidePreparedWindowsAsync(_activeHandles, cancellationToken).ConfigureAwait(false);
            if (_activeWorkspaceId == workspaceId ||
                !_workspaceHandles.TryGetValue(workspaceId, out HashSet<string>? knownHandles))
            {
                return;
            }

            log.Info(
                $"Preparing previously applied workspace. Workspace={workspaceId}; " +
                $"handles=[{string.Join(", ", knownHandles)}].");
            foreach (string handle in knownHandles.ToArray())
            {
                try
                {
                    await windowActivator
                        .ActivateWindowAsync(handle, cancellationToken)
                        .ConfigureAwait(false);
                    _preparedHandles.Add(handle);
                    log.Info($"Known workspace window made available. Handle={handle}.");
                }
                catch (AgentClientException error) when (!cancellationToken.IsCancellationRequested)
                {
                    knownHandles.Remove(handle);
                    _hiddenHandles.Remove(handle);
                    log.Warning(
                        $"Known workspace window is stale and will be resolved normally. " +
                        $"Handle={handle}; reason={error.Message}.");
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task CancelPreparationAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await HidePreparedWindowsAsync(_activeHandles, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SwitchAsync(
        WorkspaceId workspaceId,
        IReadOnlyList<WorkspaceMoveTarget> targets,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(targets);
        HashSet<string> nextHandles = targets
            .Select(target => target.Handle)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            log.Info(
                $"Workspace transition started. Previous=[{string.Join(", ", _activeHandles)}]; " +
                $"next=[{string.Join(", ", nextHandles)}].");
            foreach (string staleHandle in _activeHandles.Except(nextHandles).ToArray())
            {
                try
                {
                    await windowVisibility
                        .HideWindowAsync(staleHandle, cancellationToken)
                        .ConfigureAwait(false);
                    _hiddenHandles.Add(staleHandle);
                    log.Info($"Previous workspace window hidden. Handle={staleHandle}.");
                }
                catch (AgentClientException error) when (!cancellationToken.IsCancellationRequested)
                {
                    _hiddenHandles.Remove(staleHandle);
                    log.Failure($"Unable to hide previous workspace window. Handle={staleHandle}.", error);
                }
            }

            await HidePreparedWindowsAsync(nextHandles, cancellationToken).ConfigureAwait(false);
            _hiddenHandles.ExceptWith(nextHandles);
            _activeHandles.Clear();
            _activeHandles.UnionWith(nextHandles);
            _activeWorkspaceId = workspaceId;
            _workspaceHandles[workspaceId] = new HashSet<string>(
                nextHandles,
                StringComparer.OrdinalIgnoreCase);

            WorkspaceMoveTarget? foregroundTarget = targets.Count > 0 ? targets[0] : null;
            if (foregroundTarget is not null)
            {
                bool focused = windowFocus.BringToForeground(foregroundTarget.Handle);
                log.Info(
                    $"Workspace foreground requested. Role=\"{foregroundTarget.RoleName}\"; " +
                    $"handle={foregroundTarget.Handle}; succeeded={focused}.");
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RestoreAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (string handle in _hiddenHandles.ToArray())
            {
                try
                {
                    await windowActivator
                        .ActivateWindowAsync(handle, cancellationToken)
                        .ConfigureAwait(false);
                    log.Info($"Hidden workspace window restored during shutdown. Handle={handle}.");
                }
                catch (AgentClientException error) when (!cancellationToken.IsCancellationRequested)
                {
                    log.Warning(
                        $"Hidden workspace window could not be restored; it may have been closed. " +
                        $"Handle={handle}; reason={error.Message}.");
                }
            }

            _hiddenHandles.Clear();
            _preparedHandles.Clear();
            _activeHandles.Clear();
            _workspaceHandles.Clear();
            _activeWorkspaceId = null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _gate.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task HidePreparedWindowsAsync(
        IReadOnlySet<string> keepVisible,
        CancellationToken cancellationToken)
    {
        foreach (string handle in _preparedHandles.Except(keepVisible).ToArray())
        {
            try
            {
                await windowVisibility.HideWindowAsync(handle, cancellationToken).ConfigureAwait(false);
                _hiddenHandles.Add(handle);
                log.Info($"Prepared workspace window hidden after incomplete switch. Handle={handle}.");
            }
            catch (AgentClientException error) when (!cancellationToken.IsCancellationRequested)
            {
                log.Warning(
                    $"Prepared workspace window could not be hidden. " +
                    $"Handle={handle}; reason={error.Message}.");
            }
        }

        _preparedHandles.Clear();
    }
}
