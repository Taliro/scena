using Scena.Layouts.Model;
using Scena.Scenes.Model;

namespace Scena.Layouts.Split.Model;

public sealed class AdaptiveSplitLayout
{
    private readonly IReadOnlyList<SplitPane> _panes;

    public AdaptiveSplitLayout(
        MonitorSlot monitor,
        SplitOrientation orientation,
        IReadOnlyList<SplitPane> panes)
    {
        ArgumentNullException.ThrowIfNull(panes);

        if (!Enum.IsDefined(monitor))
        {
            throw new ArgumentOutOfRangeException(nameof(monitor));
        }

        if (!Enum.IsDefined(orientation))
        {
            throw new ArgumentOutOfRangeException(nameof(orientation));
        }

        SplitPane[] materializedPanes = panes.ToArray();
        if (materializedPanes.Length < 2)
        {
            throw new ArgumentException("A split layout requires at least two panes.", nameof(panes));
        }

        if (materializedPanes.Select(pane => pane.RoleId).Distinct().Count() != materializedPanes.Length)
        {
            throw new ArgumentException("A role can only occupy one pane in a split layout.", nameof(panes));
        }

        if (materializedPanes.Sum(pane => pane.Extent) != 1m)
        {
            throw new ArgumentException("Split pane extents must total exactly one.", nameof(panes));
        }

        Monitor = monitor;
        Orientation = orientation;
        _panes = Array.AsReadOnly(materializedPanes);
    }

    public MonitorSlot Monitor { get; }

    public SplitOrientation Orientation { get; }

    public IReadOnlyList<SplitPane> Panes => _panes;

    public static AdaptiveSplitLayout CreateEqual(
        MonitorSlot monitor,
        SplitOrientation orientation,
        IReadOnlyList<RoleId> roleIds,
        decimal minimumExtent = SplitPane.DefaultMinimumExtent)
    {
        ArgumentNullException.ThrowIfNull(roleIds);

        if (roleIds.Count < 2)
        {
            throw new ArgumentException("A split layout requires at least two roles.", nameof(roleIds));
        }

        decimal extent = 1m / roleIds.Count;
        SplitPane[] panes = new SplitPane[roleIds.Count];
        decimal allocatedExtent = 0m;

        for (int index = 0; index < roleIds.Count; index++)
        {
            decimal paneExtent = index == roleIds.Count - 1
                ? 1m - allocatedExtent
                : extent;

            panes[index] = new SplitPane(roleIds[index], paneExtent, minimumExtent);
            allocatedExtent += paneExtent;
        }

        return new AdaptiveSplitLayout(monitor, orientation, panes);
    }
}
