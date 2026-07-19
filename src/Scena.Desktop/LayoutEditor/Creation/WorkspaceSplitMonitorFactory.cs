using Scena.Desktop.LayoutEditor.Mapping;
using Scena.Desktop.LayoutEditor.ViewModels;
using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;
using Scena.Scenes.Model;
using Scena.Workspaces.Model;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Placement.Weights;
using WorkspaceSplitOrientation = Scena.Workspaces.Placement.SplitOrientation;

namespace Scena.Desktop.LayoutEditor.Creation;

public sealed class WorkspaceSplitMonitorFactory(
    IWorkspaceRoleIdMapper roleIdMapper,
    IMonitorTargetMapper monitorTargetMapper) : IWorkspaceSplitMonitorFactory
{
    public SplitMonitorViewModel Create(Workspace workspace, MonitorTarget monitor, LayoutSlotId slot)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor.Value);
        ArgumentException.ThrowIfNullOrWhiteSpace(slot.Value);

        WorkspaceRole[] roles = workspace.Roles
            .Where(role => role.Placement.Monitor == monitor && role.Placement.Slot == slot)
            .OrderBy(role => role.Placement.Order)
            .ToArray();

        if (roles.Length < 2)
        {
            throw new InvalidOperationException("A workspace split requires at least two roles in the same monitor slot.");
        }

        WorkspaceSplitOrientation orientation = EnsureSharedOrientation(roles);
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

    private static WorkspaceSplitOrientation EnsureSharedOrientation(WorkspaceRole[] roles)
    {
        WorkspaceSplitOrientation orientation = roles[0].Placement.Orientation;
        if (roles.Any(role => role.Placement.Orientation != orientation))
        {
            throw new InvalidOperationException("Roles sharing a split slot must use the same orientation.");
        }

        return orientation;
    }

    private static Scena.Layouts.Split.Model.SplitOrientation MapOrientation(
        WorkspaceSplitOrientation orientation) => orientation switch
        {
            WorkspaceSplitOrientation.Horizontal => Scena.Layouts.Split.Model.SplitOrientation.Horizontal,
            WorkspaceSplitOrientation.Vertical => Scena.Layouts.Split.Model.SplitOrientation.Vertical,
            _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, null),
        };
}
