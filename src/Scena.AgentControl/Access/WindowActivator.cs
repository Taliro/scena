using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;

namespace Scena.AgentControl.Access;

public sealed class WindowActivator(NamedPipeAgentClient client) : IWindowActivator
{
    public Task<WindowActivation> ActivateWindowAsync(
        string handle,
        CancellationToken cancellationToken = default) =>
        client.ActivateWindowAsync(handle, cancellationToken);
}
