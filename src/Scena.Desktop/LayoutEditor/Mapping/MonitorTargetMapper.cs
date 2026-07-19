using Scena.Layouts.Model;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.LayoutEditor.Mapping;

public sealed class MonitorTargetMapper : IMonitorTargetMapper
{
    public MonitorSlot Map(MonitorTarget monitorTarget) => monitorTarget.Value switch
    {
        "primary" => MonitorSlot.Primary,
        "secondary" => MonitorSlot.Secondary,
        "tertiary" => MonitorSlot.Tertiary,
        _ => throw new ArgumentOutOfRangeException(
            nameof(monitorTarget),
            monitorTarget,
            "Only primary, secondary and tertiary monitor targets can be edited."),
    };
}
