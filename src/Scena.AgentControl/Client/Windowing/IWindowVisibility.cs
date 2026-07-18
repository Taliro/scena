using Scena.AgentControl.Actions;

namespace Scena.AgentControl.Client;

public interface IWindowVisibility
{
    Task<WindowHidden> HideWindowAsync(string handle, CancellationToken cancellationToken = default);
}
