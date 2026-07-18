using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Access;

public sealed class AgentHealthProbe(NamedPipeAgentClient client) : IAgentHealthProbe
{
    public Task<AgentHealth> GetHealthAsync(CancellationToken cancellationToken = default) =>
        client.GetHealthAsync(cancellationToken);
}
