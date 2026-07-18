using Scena.AgentControl.Actions;

namespace Scena.AgentControl.Client;

public interface IWindowActivator
{
    Task<WindowActivation> ActivateWindowAsync(string handle, CancellationToken cancellationToken = default);
}
