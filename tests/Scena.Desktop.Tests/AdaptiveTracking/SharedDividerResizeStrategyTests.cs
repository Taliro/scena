using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Desktop.AdaptiveTracking.Resizing;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.Tests.AdaptiveTracking;

public sealed class SharedDividerResizeStrategyTests
{
    private readonly SharedDividerResizeStrategy _strategy = new(minimumPaneExtent: 100);

    [Fact]
    public void MovingTheRightEdgeResizesOnlyTheTwoAdjacentHorizontalPanes()
    {
        AdaptiveWindowGroup group = HorizontalGroup();

        AdaptiveResizePlan plan = Assert.IsType<AdaptiveResizePlan>(
            _strategy.Resize(group, "0x1", new WindowBounds(0, 0, 450, 600)));

        Assert.Equal(
            [
                new WindowBounds(0, 0, 450, 600),
                new WindowBounds(450, 0, 250, 600),
                new WindowBounds(700, 0, 300, 600),
            ],
            plan.Group.Windows.Select(window => window.Bounds));
        Assert.Equal(["0x1", "0x2"], plan.WindowsToMove.Select(window => window.Handle));
        Assert.Equal(group.OuterBounds, plan.Group.OuterBounds);
    }

    [Fact]
    public void MovingTheLeftEdgeUsesTheSameSharedHorizontalDivider()
    {
        AdaptiveWindowGroup group = HorizontalGroup();

        AdaptiveResizePlan plan = Assert.IsType<AdaptiveResizePlan>(
            _strategy.Resize(group, "0x2", new WindowBounds(350, 0, 350, 600)));

        Assert.Equal(new WindowBounds(0, 0, 350, 600), plan.Group.Windows[0].Bounds);
        Assert.Equal(new WindowBounds(350, 0, 350, 600), plan.Group.Windows[1].Bounds);
        Assert.Equal(new WindowBounds(700, 0, 300, 600), plan.Group.Windows[2].Bounds);
    }

    [Fact]
    public void MovingTheBottomEdgeResizesAdjacentVerticalPanes()
    {
        AdaptiveWindowGroup group = VerticalGroup();

        AdaptiveResizePlan plan = Assert.IsType<AdaptiveResizePlan>(
            _strategy.Resize(group, "0x1", new WindowBounds(0, 0, 800, 500)));

        Assert.Equal(new WindowBounds(0, 0, 800, 500), plan.Group.Windows[0].Bounds);
        Assert.Equal(new WindowBounds(0, 500, 800, 200), plan.Group.Windows[1].Bounds);
        Assert.Equal(new WindowBounds(0, 700, 800, 300), plan.Group.Windows[2].Bounds);
        Assert.Equal(group.OuterBounds, plan.Group.OuterBounds);
    }

    [Fact]
    public void MovingTheTopEdgeUsesTheSameSharedVerticalDivider()
    {
        AdaptiveWindowGroup group = VerticalGroup();

        AdaptiveResizePlan plan = Assert.IsType<AdaptiveResizePlan>(
            _strategy.Resize(group, "0x2", new WindowBounds(0, 250, 800, 450)));

        Assert.Equal(new WindowBounds(0, 0, 800, 250), plan.Group.Windows[0].Bounds);
        Assert.Equal(new WindowBounds(0, 250, 800, 450), plan.Group.Windows[1].Bounds);
    }

    [Theory]
    [InlineData(20, 100, 600)]
    [InlineData(680, 600, 100)]
    public void ClampsAHorizontalDividerToBothMinimumPaneSizes(
        int requestedRight,
        int expectedLeadingWidth,
        int expectedTrailingWidth)
    {
        AdaptiveWindowGroup group = HorizontalGroup();

        AdaptiveResizePlan plan = Assert.IsType<AdaptiveResizePlan>(
            _strategy.Resize(group, "0x1", new WindowBounds(0, 0, requestedRight, 600)));

        Assert.Equal(expectedLeadingWidth, plan.Group.Windows[0].Bounds.Width);
        Assert.Equal(expectedTrailingWidth, plan.Group.Windows[1].Bounds.Width);
        Assert.Equal(1000, plan.Group.Windows.Sum(window => window.Bounds.Width));
    }

    [Fact]
    public void RejectsAnOuterEdgeResizeAndRestoresTheWorkAreaBoundary()
    {
        AdaptiveWindowGroup group = HorizontalGroup();

        AdaptiveResizePlan plan = Assert.IsType<AdaptiveResizePlan>(
            _strategy.Resize(group, "0x1", new WindowBounds(-50, 0, 450, 600)));

        AdaptiveTrackedWindow restored = Assert.Single(plan.WindowsToMove);
        Assert.Equal(group.Windows[0], restored);
        Assert.Equal(group.OuterBounds, plan.Group.OuterBounds);
    }

    private static AdaptiveWindowGroup HorizontalGroup() =>
        new(
            SplitOrientation.Horizontal,
            [
                Window("0x1", 0, 0, 400, 600),
                Window("0x2", 400, 0, 300, 600),
                Window("0x3", 700, 0, 300, 600),
            ]);

    private static AdaptiveWindowGroup VerticalGroup() =>
        new(
            SplitOrientation.Vertical,
            [
                Window("0x1", 0, 0, 800, 300),
                Window("0x2", 0, 300, 800, 400),
                Window("0x3", 0, 700, 800, 300),
            ]);

    private static AdaptiveTrackedWindow Window(
        string handle,
        int left,
        int top,
        int width,
        int height) => new(handle, new WindowBounds(left, top, width, height));
}
