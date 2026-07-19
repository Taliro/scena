using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.WorkspaceExecution.Monitors;

public interface IMonitorResolutionStrategy
{
    MonitorSnapshot? Resolve(MonitorTarget target, IEnumerable<MonitorSnapshot> monitors);
}
