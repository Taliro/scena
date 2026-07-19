using System.ComponentModel;
using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.Programs.Launching;
using Scena.Desktop.WorkspaceExecution.Matching;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Model;

namespace Scena.Desktop.WorkspaceExecution.Resolution;

public sealed class PollingWorkspaceWindowResolver(
    IDesktopSnapshotReader snapshotReader,
    IWindowMatchStrategy windowMatchStrategy,
    IProgramLauncher programLauncher,
    IDiagnosticLogger? diagnosticLogger = null) : IWorkspaceWindowResolver
{
    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan DefaultResolutionTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan DuplicateWindowTimeout = TimeSpan.FromSeconds(1.5);
    private readonly IDiagnosticLogger _log = diagnosticLogger ?? NullDiagnosticLogger.Instance;

    public async Task<WorkspaceWindowResolution> ResolveAsync(
        IReadOnlyList<WorkspaceRole> roles,
        DesktopSnapshot initialSnapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(roles);
        ArgumentNullException.ThrowIfNull(initialSnapshot);

        List<WorkspaceWindowAssignment> assignments = [];
        List<WorkspaceRole> unresolved = roles.ToList();
        HashSet<string> assignedHandles = new(StringComparer.OrdinalIgnoreCase);
        _log.Info(
            $"Resolving workspace windows. Roles={roles.Count}; snapshotWindows={initialSnapshot.Windows.Count}.");
        ResolveAvailable(unresolved, initialSnapshot.Windows, assignments, assignedHandles);

        if (unresolved.Count == 0)
        {
            return new WorkspaceWindowResolution(assignments, [], initialSnapshot.Monitors);
        }

        LaunchMissing(unresolved);
        DesktopSnapshot latestSnapshot = initialSnapshot;
        long startedAt = Environment.TickCount64;
        Dictionary<WorkspaceRoleId, long> deadlines = unresolved.ToDictionary(
            role => role.Id,
            role => startedAt + (long)GetResolutionTimeout(role, roles).TotalMilliseconds);
        while (unresolved.Any(role => Environment.TickCount64 < deadlines[role.Id]))
        {
            await Task.Delay(DefaultPollInterval, cancellationToken).ConfigureAwait(false);
            latestSnapshot = await snapshotReader
                .GetSnapshotAsync(cancellationToken)
                .ConfigureAwait(false);
            ResolveAvailable(unresolved, latestSnapshot.Windows, assignments, assignedHandles);
        }

        if (unresolved.Count > 0)
        {
            _log.Warning(
                $"Workspace window resolution timed out. Missing=[{string.Join(", ", unresolved.Select(role => role.Name.Value))}].");
        }

        return new WorkspaceWindowResolution(assignments, unresolved, latestSnapshot.Monitors);
    }

    private static TimeSpan GetResolutionTimeout(
        WorkspaceRole role,
        IEnumerable<WorkspaceRole> roles) => roles.Any(candidate =>
            candidate.Id != role.Id && HasSameWindowIdentity(candidate, role))
                ? DuplicateWindowTimeout
                : DefaultResolutionTimeout;

    private static bool HasSameWindowIdentity(WorkspaceRole left, WorkspaceRole right) =>
        left.Program.LaunchKind == right.Program.LaunchKind &&
        string.Equals(left.Program.LaunchTarget, right.Program.LaunchTarget, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(left.Program.ExecutablePath, right.Program.ExecutablePath, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(
            left.Program.WindowMatch?.WindowClass,
            right.Program.WindowMatch?.WindowClass,
            StringComparison.OrdinalIgnoreCase) &&
        string.Equals(
            left.Program.WindowMatch?.TitleContains,
            right.Program.WindowMatch?.TitleContains,
            StringComparison.OrdinalIgnoreCase);

    private void ResolveAvailable(
        List<WorkspaceRole> unresolved,
        IEnumerable<WindowSnapshot> windows,
        List<WorkspaceWindowAssignment> assignments,
        HashSet<string> assignedHandles)
    {
        int previousCount;
        do
        {
            previousCount = unresolved.Count;
            foreach (WorkspaceRole role in unresolved.ToArray())
            {
                WindowSnapshot? window = windowMatchStrategy.FindMatch(
                    role.Program,
                    windows,
                    assignedHandles);
                if (window is null)
                {
                    continue;
                }

                assignedHandles.Add(window.Handle);
                assignments.Add(new WorkspaceWindowAssignment(role, window));
                unresolved.Remove(role);
                _log.Info(
                    $"Workspace role matched. Role=\"{role.Name.Value}\"; handle={window.Handle}; " +
                    $"process={window.ProcessId}; executable=\"{window.ExecutablePath}\"; " +
                    $"title=\"{window.Title}\"; visible={window.IsVisible}.");
            }
        }
        while (unresolved.Count > 0 && unresolved.Count < previousCount);
    }

    private void LaunchMissing(IEnumerable<WorkspaceRole> roles)
    {
        foreach (WorkspaceRole role in roles)
        {
            _log.Info(
                $"No existing window matched role \"{role.Name.Value}\". " +
                $"Launching target=\"{role.Program.LaunchTarget}\"; " +
                $"class=\"{role.Program.WindowMatch?.WindowClass ?? "<any>"}\"; " +
                $"titleContains=\"{role.Program.WindowMatch?.TitleContains ?? "<any>"}\".");
            try
            {
                programLauncher.Launch(role.Program.LaunchTarget);
            }
            catch (InvalidOperationException error)
            {
                // A failed launch remains unresolved and is reported to the caller.
                _log.Failure($"Role launch failed. Role=\"{role.Name.Value}\".", error);
            }
            catch (Win32Exception error)
            {
                // A failed launch remains unresolved and is reported to the caller.
                _log.Failure($"Role launch failed. Role=\"{role.Name.Value}\".", error);
            }
            catch (FileNotFoundException error)
            {
                // A failed launch remains unresolved and is reported to the caller.
                _log.Failure($"Role launch failed. Role=\"{role.Name.Value}\".", error);
            }
        }
    }
}
