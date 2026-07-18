using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.Discovery.Monitors;

public interface IMonitorPresentationMapper
{
    IReadOnlyList<ObservedMonitorViewModel> Map(IEnumerable<MonitorSnapshot> monitors);
}
