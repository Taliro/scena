using System.ComponentModel;
using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;
using Scena.Desktop.Interventions.Runtime.State;
using Scena.Desktop.Interventions.Runtime.Matching;
using Scena.Desktop.Programs.Launching;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Interventions.Runtime;

public sealed class InterventionController(
    IDesktopSnapshotReader snapshotReader,
    IWindowActivator windowActivator,
    IWindowVisibility windowVisibility,
    IProgramLauncher programLauncher,
    IInterventionWindowMatchStrategy windowMatchStrategy) : IInterventionController, IDisposable
{
    private const int MaximumPollAttempts = 200;
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    private readonly Dictionary<WorkspaceRoleId, string> _hiddenHandles = [];
    private readonly List<InterventionFrame> _stack = [];
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<InterventionToggleResult> ActivateAsync(
        WorkspaceRole role,
        CancellationToken cancellationToken = default)
    {
        EnsureIntervention(role);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            int openFrameIndex = _stack.FindIndex(frame => frame.RoleId == role.Id);
            if (openFrameIndex >= 0)
            {
                InterventionFrame frame = _stack[openFrameIndex];
                try
                {
                    await windowActivator
                        .ActivateWindowAsync(frame.Handle, cancellationToken)
                        .ConfigureAwait(false);
                    return Opened(role.Id, frame.Handle);
                }
                catch (Exception) when (!cancellationToken.IsCancellationRequested)
                {
                    _stack.RemoveAt(openFrameIndex);
                    _hiddenHandles.Remove(role.Id);
                }
            }

            return await OpenAsync(role, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<InterventionToggleResult> ToggleAsync(
        WorkspaceRole role,
        CancellationToken cancellationToken = default)
    {
        EnsureIntervention(role);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            int openFrameIndex = _stack.FindIndex(frame => frame.RoleId == role.Id);
            if (openFrameIndex >= 0)
            {
                string handle = _stack[openFrameIndex].Handle;
                await CloseThroughAsync(openFrameIndex, cancellationToken).ConfigureAwait(false);
                return new InterventionToggleResult(
                    role.Id,
                    InterventionToggleOutcome.Closed,
                    handle);
            }

            return await OpenAsync(role, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task CloseAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await CloseThroughAsync(0, cancellationToken).ConfigureAwait(false);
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
            await CloseThroughAsync(0, cancellationToken).ConfigureAwait(false);
            string[] hiddenHandles = _hiddenHandles.Values
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            _hiddenHandles.Clear();

            foreach (string handle in hiddenHandles)
            {
                try
                {
                    await windowActivator
                        .ActivateWindowAsync(handle, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (Exception) when (!cancellationToken.IsCancellationRequested)
                {
                    // A user may close an intervention while it is hidden. Restore
                    // every remaining handle without preventing shutdown.
                }
            }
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

    private static InterventionToggleResult Opened(WorkspaceRoleId roleId, string handle) =>
        new(roleId, InterventionToggleOutcome.Opened, handle);

    private static void EnsureIntervention(WorkspaceRole role)
    {
        ArgumentNullException.ThrowIfNull(role);
        if (!role.IsIntervention)
        {
            throw new ArgumentException(
                "Only workspace roles configured as interventions can be activated.",
                nameof(role));
        }
    }

    private async Task<InterventionToggleResult> OpenAsync(
        WorkspaceRole role,
        CancellationToken cancellationToken)
    {
        WindowActivation? cachedActivation = await TryActivateCachedAsync(
                role.Id,
                cancellationToken)
            .ConfigureAwait(false);
        if (cachedActivation is not null)
        {
            Push(role.Id, cachedActivation);
            return Opened(role.Id, cachedActivation.Handle);
        }

        WindowSnapshot? window = await ResolveWindowAsync(role, cancellationToken)
            .ConfigureAwait(false);
        if (window is null)
        {
            return new InterventionToggleResult(
                role.Id,
                InterventionToggleOutcome.Unavailable,
                null);
        }

        WindowActivation activation = await windowActivator
            .ActivateWindowAsync(window.Handle, cancellationToken)
            .ConfigureAwait(false);
        _hiddenHandles[role.Id] = activation.Handle;
        Push(role.Id, activation);
        return Opened(role.Id, activation.Handle);
    }

    private void Push(WorkspaceRoleId roleId, WindowActivation activation)
    {
        string? previousHandle = string.Equals(
            activation.PreviousHandle,
            activation.Handle,
            StringComparison.OrdinalIgnoreCase)
            ? null
            : activation.PreviousHandle;
        _stack.Add(new InterventionFrame(roleId, activation.Handle, previousHandle));
    }

    private async Task<WindowActivation?> TryActivateCachedAsync(
        WorkspaceRoleId roleId,
        CancellationToken cancellationToken)
    {
        if (!_hiddenHandles.TryGetValue(roleId, out string? handle))
        {
            return null;
        }

        try
        {
            return await windowActivator
                .ActivateWindowAsync(handle, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            _hiddenHandles.Remove(roleId);
            return null;
        }
    }

    private async Task<WindowSnapshot?> ResolveWindowAsync(
        WorkspaceRole role,
        CancellationToken cancellationToken)
    {
        DesktopSnapshot snapshot = await snapshotReader
            .GetSnapshotAsync(cancellationToken)
            .ConfigureAwait(false);
        WindowSnapshot? match = FindMatch(role, snapshot);
        if (match is not null)
        {
            return match;
        }

        try
        {
            programLauncher.Launch(role.Program.LaunchTarget);
        }
        catch (Exception exception) when (IsLaunchFailure(exception))
        {
            return null;
        }

        for (int attempt = 0; attempt < MaximumPollAttempts; attempt++)
        {
            snapshot = await snapshotReader
                .GetSnapshotAsync(cancellationToken)
                .ConfigureAwait(false);
            match = FindMatch(role, snapshot);
            if (match is not null)
            {
                return match;
            }

            if (attempt + 1 < MaximumPollAttempts)
            {
                await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
            }
        }

        return null;
    }

    private WindowSnapshot? FindMatch(WorkspaceRole role, DesktopSnapshot snapshot)
    {
        HashSet<string> excludedHandles = _stack
            .Select(frame => frame.Handle)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return windowMatchStrategy.FindMatch(role.Program, snapshot.Windows, excludedHandles);
    }

    private async Task CloseThroughAsync(int targetIndex, CancellationToken cancellationToken)
    {
        while (_stack.Count > targetIndex)
        {
            InterventionFrame frame = _stack[^1];
            await windowVisibility
                .HideWindowAsync(frame.Handle, cancellationToken)
                .ConfigureAwait(false);
            _stack.RemoveAt(_stack.Count - 1);
            _hiddenHandles[frame.RoleId] = frame.Handle;

            if (frame.PreviousHandle is null ||
                string.Equals(frame.PreviousHandle, frame.Handle, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                await windowActivator
                    .ActivateWindowAsync(frame.PreviousHandle, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // The intervention itself is already closed. A previous window may
                // have been closed independently, so restoration is best effort.
            }
        }
    }

    private static bool IsLaunchFailure(Exception exception) =>
        exception is InvalidOperationException or Win32Exception or FileNotFoundException;
}
