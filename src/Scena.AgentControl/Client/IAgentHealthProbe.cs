using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Client;

public interface IAgentHealthProbe
{
    Task<AgentHealth> GetHealthAsync(CancellationToken cancellationToken = default);
}
