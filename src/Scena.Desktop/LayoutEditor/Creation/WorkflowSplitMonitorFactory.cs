using Scena.Desktop.LayoutEditor.Mapping;
using Scena.Desktop.LayoutEditor.ViewModels;
using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;
using Scena.Scenes.Model;
using Scena.Workflows.Model;
using Scena.Workflows.Placement;
using Scena.Workflows.Placement.Weights;
using WorkflowSplitOrientation = Scena.Workflows.Placement.SplitOrientation;

namespace Scena.Desktop.LayoutEditor.Creation;

public sealed class WorkflowSplitMonitorFactory(
    IWorkflowRoleIdMapper roleIdMapper,
    IMonitorTargetMapper monitorTargetMapper) : IWorkflowSplitMonitorFactory
{
    public SplitMonitorViewModel Create(Workflow workflow, MonitorTarget monitor, LayoutSlotId slot)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor.Value);
        ArgumentException.ThrowIfNullOrWhiteSpace(slot.Value);

        WorkflowRole[] roles = workflow.Roles
            .Where(role => role.Placement.Monitor == monitor && role.Placement.Slot == slot)
            .OrderBy(role => role.Placement.Order)
            .ToArray();

        if (roles.Length < 2)
        {
            throw new InvalidOperationException("A workspace split requires at least two roles in the same monitor slot.");
        }

        WorkflowSplitOrientation orientation = EnsureSharedOrientation(roles);
        PlacementWeightDistribution distribution = PlacementWeightDistribution.Create(
            roles.Select(role => role.Placement.Weight));
        SplitPane[] panes = new SplitPane[roles.Length];
        Dictionary<RoleId, string> paneNames = new(roles.Length);

        for (int index = 0; index < roles.Length; index++)
        {
            RoleId roleId = roleIdMapper.Map(roles[index].Id);
            panes[index] = new SplitPane(
                roleId,
                distribution.Extents[index],
                distribution.MinimumExtent);
            paneNames.Add(roleId, roles[index].Name.Value);
        }

        AdaptiveSplitLayout layout = new(
            monitorTargetMapper.Map(monitor),
            MapOrientation(orientation),
            panes);
        return new SplitMonitorViewModel(layout, paneNames);
    }

    private static WorkflowSplitOrientation EnsureSharedOrientation(WorkflowRole[] roles)
    {
        WorkflowSplitOrientation orientation = roles[0].Placement.Orientation;
        if (roles.Any(role => role.Placement.Orientation != orientation))
        {
            throw new InvalidOperationException("Roles sharing a split slot must use the same orientation.");
        }

        return orientation;
    }

    private static Scena.Layouts.Split.Model.SplitOrientation MapOrientation(
        WorkflowSplitOrientation orientation) => orientation switch
        {
            WorkflowSplitOrientation.Horizontal => Scena.Layouts.Split.Model.SplitOrientation.Horizontal,
            WorkflowSplitOrientation.Vertical => Scena.Layouts.Split.Model.SplitOrientation.Vertical,
            _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, null),
        };
}
