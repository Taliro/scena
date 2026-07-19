using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.Tests.WorkspaceExecution.Fakes;

internal sealed class SequenceDesktopSnapshotReader(params DesktopSnapshot[] snapshots) : IDesktopSnapshotReader
{
    private int _nextIndex;

    public Task<DesktopSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (snapshots.Length == 0)
        {
            throw new InvalidOperationException("At least one desktop snapshot is required.");
        }

        int index = Math.Min(_nextIndex, snapshots.Length - 1);
        _nextIndex++;
        return Task.FromResult(snapshots[index]);
    }
}
