using System.Diagnostics;

namespace Scena.AgentControl.Launching.Processes.Lifetime;

public interface IAgentProcessLifetimeGuard : IDisposable
{
    void Attach(Process process);
}
