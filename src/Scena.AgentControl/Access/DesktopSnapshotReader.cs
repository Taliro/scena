using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Access;

public sealed class DesktopSnapshotReader(NamedPipeAgentClient client) : IDesktopSnapshotReader
{
    public Task<DesktopSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
        client.GetSnapshotAsync(cancellationToken);
}
