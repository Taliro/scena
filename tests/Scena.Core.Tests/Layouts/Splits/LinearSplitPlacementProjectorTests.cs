using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;
using Scena.Layouts.Split.Projection;
using Scena.Scenes.Model;

namespace Scena.Core.Tests.Layouts.Splits;

public sealed class LinearSplitPlacementProjectorTests
{
    [Fact]
    public void ProjectCreatesContiguousHorizontalPlacements()
    {
        AdaptiveSplitLayout layout = CreateLayout(SplitOrientation.Horizontal);

        IReadOnlyList<WindowPlacement> placements = new LinearSplitPlacementProjector().Project(layout);

        Assert.Equal(new NormalizedBounds(0, 0, 0.2, 1), placements[0].Bounds);
        Assert.Equal(new NormalizedBounds(0.2, 0, 0.3, 1), placements[1].Bounds);
        Assert.Equal(new NormalizedBounds(0.5, 0, 0.5, 1), placements[2].Bounds);
        Assert.All(placements, placement => Assert.Equal(MonitorSlot.Secondary, placement.Monitor));
    }

    [Fact]
    public void ProjectCreatesContiguousVerticalPlacements()
    {
        AdaptiveSplitLayout layout = CreateLayout(SplitOrientation.Vertical);

        IReadOnlyList<WindowPlacement> placements = new LinearSplitPlacementProjector().Project(layout);

        Assert.Equal(new NormalizedBounds(0, 0, 1, 0.2), placements[0].Bounds);
        Assert.Equal(new NormalizedBounds(0, 0.2, 1, 0.3), placements[1].Bounds);
        Assert.Equal(new NormalizedBounds(0, 0.5, 1, 0.5), placements[2].Bounds);
    }

    private static AdaptiveSplitLayout CreateLayout(SplitOrientation orientation) => new(
        MonitorSlot.Secondary,
        orientation,
        [
            new SplitPane(new RoleId("one"), 0.2m),
            new SplitPane(new RoleId("two"), 0.3m),
            new SplitPane(new RoleId("three"), 0.5m),
        ]);
}
