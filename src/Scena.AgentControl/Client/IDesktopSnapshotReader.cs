using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Client;

public interface IDesktopSnapshotReader
{
    Task<DesktopSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);
}
