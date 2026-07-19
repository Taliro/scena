using Scena.Layouts.Model;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.LayoutEditor.Mapping;

public interface IMonitorTargetMapper
{
    MonitorSlot Map(MonitorTarget monitorTarget);
}
