namespace Scena.AgentControl.Launching.Processes;

public interface IAgentProcessSupervisor : IDisposable
{
    void Start();

    Task StopAsync(CancellationToken cancellationToken = default);
}
