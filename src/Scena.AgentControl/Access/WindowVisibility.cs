using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;

namespace Scena.AgentControl.Access;

public sealed class WindowVisibility(NamedPipeAgentClient client) : IWindowVisibility
{
    public Task<WindowHidden> HideWindowAsync(
        string handle,
        CancellationToken cancellationToken = default) =>
        client.HideWindowAsync(handle, cancellationToken);
}
