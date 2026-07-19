using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Grouping;
using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.Tests.AdaptiveTracking;

public sealed class GeometricAdaptiveWindowGroupStrategyTests
{
    private readonly GeometricAdaptiveWindowGroupStrategy _strategy = new();

    [Fact]
    public void InfersAnOrderedHorizontalGroupOfNContiguousPanes()
    {
        WorkspaceMoveTarget[] targets =
        [
            Target("0x3", new WindowBounds(700, 20, 300, 600)),
            Target("0x1", new WindowBounds(0, 20, 400, 600)),
            Target("0x2", new WindowBounds(400, 20, 300, 600)),
        ];

        AdaptiveWindowGroup group = Assert.Single(_strategy.Infer(targets));

        Assert.Equal(SplitOrientation.Horizontal, group.Orientation);
        Assert.Equal(["0x1", "0x2", "0x3"], group.Windows.Select(window => window.Handle));
        Assert.Equal(new WindowBounds(0, 20, 1000, 600), group.OuterBounds);
    }

    [Fact]
    public void InfersVerticalGroupsWithoutJoiningSeparatedRuns()
    {
        WorkspaceMoveTarget[] targets =
        [
            Target("0x1", new WindowBounds(10, 0, 500, 300)),
            Target("0x2", new WindowBounds(10, 300, 500, 500)),
            Target("0x3", new WindowBounds(700, 0, 500, 300)),
            Target("0x4", new WindowBounds(700, 300, 500, 500)),
        ];

        IReadOnlyList<AdaptiveWindowGroup> groups = _strategy.Infer(targets);

        Assert.Equal(2, groups.Count);
        Assert.All(groups, group => Assert.Equal(SplitOrientation.Vertical, group.Orientation));
        Assert.Equal(
            [["0x1", "0x2"], ["0x3", "0x4"]],
            groups
                .OrderBy(group => group.OuterBounds.Left)
                .Select(group => group.Windows.Select(window => window.Handle).ToArray())
                .ToArray());
    }

    [Fact]
    public void DoesNotTrackAnIsolatedWindow()
    {
        IReadOnlyList<AdaptiveWindowGroup> groups = _strategy.Infer(
            [Target("0x1", new WindowBounds(0, 0, 1000, 600))]);

        Assert.Empty(groups);
    }

    private static WorkspaceMoveTarget Target(string handle, WindowBounds bounds) =>
        new(handle, bounds, handle);
}
