using Scena.AgentControl.Snapshots;
using Scena.Workflows.Placement;

namespace Scena.Desktop.WorkflowExecution.Monitors;

public interface IMonitorResolutionStrategy
{
    MonitorSnapshot? Resolve(MonitorTarget target, IEnumerable<MonitorSnapshot> monitors);
}
