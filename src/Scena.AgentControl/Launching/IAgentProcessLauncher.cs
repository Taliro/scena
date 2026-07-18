namespace Scena.AgentControl.Launching;

public interface IAgentProcessLauncher
{
    Task EnsureStartedAsync(CancellationToken cancellationToken = default);

    Task StopOwnedAsync(CancellationToken cancellationToken = default);
}
