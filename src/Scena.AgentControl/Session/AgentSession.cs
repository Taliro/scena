using Scena.AgentControl.Client;
using Scena.AgentControl.Launching;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Session;

public sealed class AgentSession(IAgentProcessLauncher launcher, IAgentHealthProbe healthProbe) : IAgentSession
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(40);

    public async Task<AgentConnectionStatus> ConnectAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await launcher.EnsureStartedAsync(cancellationToken).ConfigureAwait(false);

            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(StartupTimeout);

            while (!timeout.IsCancellationRequested)
            {
                try
                {
                    AgentHealth health = await healthProbe.GetHealthAsync(timeout.Token).ConfigureAwait(false);
                    return new AgentConnectionStatus(AgentConnectionState.Ready, health.ProcessId);
                }
                catch (AgentClientException)
                {
                    await Task.Delay(RetryDelay, timeout.Token).ConfigureAwait(false);
                }
            }
        }
        catch (Exception error) when (error is AgentClientException or FileNotFoundException or InvalidOperationException or OperationCanceledException)
        {
            return new AgentConnectionStatus(AgentConnectionState.Unavailable, null);
        }

        return new AgentConnectionStatus(AgentConnectionState.Unavailable, null);
    }
}
