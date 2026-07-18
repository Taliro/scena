using System.ComponentModel;
using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;
using Scena.Desktop.Programs.Launching;
using Scena.Desktop.WorkflowExecution.Matching;
using Scena.Workflows.Model;

namespace Scena.Desktop.WorkflowExecution.Resolution;

public sealed class PollingWorkflowWindowResolver(
    IDesktopSnapshotReader snapshotReader,
    IWindowMatchStrategy windowMatchStrategy,
    IProgramLauncher programLauncher) : IWorkflowWindowResolver
{
    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(50);
    private const int DefaultMaximumPollAttempts = 40;

    public async Task<WorkflowWindowResolution> ResolveAsync(
        IReadOnlyList<WorkflowRole> roles,
        DesktopSnapshot initialSnapshot,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(roles);
        ArgumentNullException.ThrowIfNull(initialSnapshot);

        List<WorkflowWindowAssignment> assignments = [];
        List<WorkflowRole> unresolved = roles.ToList();
        HashSet<string> assignedHandles = new(StringComparer.OrdinalIgnoreCase);
        ResolveAvailable(unresolved, initialSnapshot.Windows, assignments, assignedHandles);

        if (unresolved.Count == 0)
        {
            return new WorkflowWindowResolution(assignments, [], initialSnapshot.Monitors);
        }

        LaunchMissing(unresolved);
        DesktopSnapshot latestSnapshot = initialSnapshot;
        for (int attempt = 0; attempt < DefaultMaximumPollAttempts && unresolved.Count > 0; attempt++)
        {
            await Task.Delay(DefaultPollInterval, cancellationToken).ConfigureAwait(false);
            latestSnapshot = await snapshotReader
                .GetSnapshotAsync(cancellationToken)
                .ConfigureAwait(false);
            ResolveAvailable(unresolved, latestSnapshot.Windows, assignments, assignedHandles);
        }

        return new WorkflowWindowResolution(assignments, unresolved, latestSnapshot.Monitors);
    }

    private void ResolveAvailable(
        List<WorkflowRole> unresolved,
        IEnumerable<WindowSnapshot> windows,
        List<WorkflowWindowAssignment> assignments,
        HashSet<string> assignedHandles)
    {
        int previousCount;
        do
        {
            previousCount = unresolved.Count;
            foreach (WorkflowRole role in unresolved.ToArray())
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
                assignments.Add(new WorkflowWindowAssignment(role, window));
                unresolved.Remove(role);
            }
        }
        while (unresolved.Count > 0 && unresolved.Count < previousCount);
    }

    private void LaunchMissing(IEnumerable<WorkflowRole> roles)
    {
        foreach (WorkflowRole role in roles)
        {
            try
            {
                programLauncher.Launch(role.Program.LaunchTarget);
            }
            catch (InvalidOperationException)
            {
                // A failed launch remains unresolved and is reported to the caller.
            }
            catch (Win32Exception)
            {
                // A failed launch remains unresolved and is reported to the caller.
            }
            catch (FileNotFoundException)
            {
                // A failed launch remains unresolved and is reported to the caller.
            }
        }
    }
}
