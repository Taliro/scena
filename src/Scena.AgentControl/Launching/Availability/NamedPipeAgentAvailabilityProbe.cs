using System.IO.Pipes;
using Scena.AgentControl.Protocol;

namespace Scena.AgentControl.Launching.Availability;

public sealed class NamedPipeAgentAvailabilityProbe : IAgentAvailabilityProbe
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromMilliseconds(80);

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        await using NamedPipeClientStream probe = new(".", AgentProtocol.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ProbeTimeout);

        try
        {
            await probe.ConnectAsync(timeout.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
