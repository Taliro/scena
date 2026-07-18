using Scena.AgentControl.Launching.Availability;
using Scena.AgentControl.Launching.Processes;

namespace Scena.AgentControl.Launching;

public sealed class AgentProcessLauncher(
    IAgentAvailabilityProbe availabilityProbe,
    IAgentProcessSupervisor processSupervisor) : IAgentProcessLauncher, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _disposed;

    public async Task EnsureStartedAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (await availabilityProbe.IsAvailableAsync(cancellationToken).ConfigureAwait(false))
            {
                return;
            }

            processSupervisor.Start();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task StopOwnedAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await processSupervisor.StopAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        processSupervisor.Dispose();
        _gate.Dispose();
        _disposed = true;
    }
}
