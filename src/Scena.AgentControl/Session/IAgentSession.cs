namespace Scena.AgentControl.Session;

public interface IAgentSession
{
    Task<AgentConnectionStatus> ConnectAsync(CancellationToken cancellationToken = default);
}

