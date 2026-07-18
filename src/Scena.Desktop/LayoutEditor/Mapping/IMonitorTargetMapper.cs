using Scena.Layouts.Model;
using Scena.Workflows.Placement;

namespace Scena.Desktop.LayoutEditor.Mapping;

public interface IMonitorTargetMapper
{
    MonitorSlot Map(MonitorTarget monitorTarget);
}
