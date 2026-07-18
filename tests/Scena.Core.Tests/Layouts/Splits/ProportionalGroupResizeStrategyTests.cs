using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;
using Scena.Layouts.Split.Resizing;
using Scena.Scenes.Model;

namespace Scena.Core.Tests.Layouts.Splits;

public sealed class ProportionalGroupResizeStrategyTests
{
    [Fact]
    public void ResizeAdaptsEveryPaneOnBothSidesOfTheDivider()
    {
        AdaptiveSplitLayout layout = CreateEqualFourPaneLayout();

        SplitResizeResult result = new ProportionalGroupResizeStrategy().Resize(layout, 1, 0.2m);

        Assert.Equal([0.35m, 0.35m, 0.15m, 0.15m], result.Layout.Panes.Select(pane => pane.Extent));
        Assert.Equal(1m, result.Layout.Panes.Sum(pane => pane.Extent));
        Assert.False(result.WasClamped);
    }

    [Fact]
    public void ResizeClampsWhenEveryPaneOnTheShrinkingSideReachesItsMinimum()
    {
        AdaptiveSplitLayout layout = CreateEqualFourPaneLayout();

        SplitResizeResult result = new ProportionalGroupResizeStrategy().Resize(layout, 1, 0.8m);

        Assert.Equal([0.4m, 0.4m, 0.1m, 0.1m], result.Layout.Panes.Select(pane => pane.Extent));
        Assert.Equal(0.3m, result.AppliedDelta);
        Assert.True(result.WasClamped);
        Assert.Equal(1m, result.Layout.Panes.Sum(pane => pane.Extent));
    }

    [Fact]
    public void ResizeSupportsMovingTheDividerTowardTheLeadingPanes()
    {
        AdaptiveSplitLayout layout = CreateEqualFourPaneLayout();

        SplitResizeResult result = new ProportionalGroupResizeStrategy().Resize(layout, 1, -0.2m);

        Assert.Equal([0.15m, 0.15m, 0.35m, 0.35m], result.Layout.Panes.Select(pane => pane.Extent));
        Assert.Equal(-0.2m, result.AppliedDelta);
        Assert.Equal(1m, result.Layout.Panes.Sum(pane => pane.Extent));
    }

    [Fact]
    public void ResizeLeavesAPaneAtItsMinimumAndUsesRemainingCapacity()
    {
        AdaptiveSplitLayout layout = new(
            MonitorSlot.Primary,
            SplitOrientation.Vertical,
            [
                new SplitPane(new RoleId("one"), 0.4m),
                new SplitPane(new RoleId("two"), 0.1m),
                new SplitPane(new RoleId("three"), 0.5m),
            ]);

        SplitResizeResult result = new ProportionalGroupResizeStrategy().Resize(layout, 0, 0.2m);

        Assert.Equal([0.6m, 0.1m, 0.3m], result.Layout.Panes.Select(pane => pane.Extent));
        Assert.Equal(1m, result.Layout.Panes.Sum(pane => pane.Extent));
    }

    private static AdaptiveSplitLayout CreateEqualFourPaneLayout() => AdaptiveSplitLayout.CreateEqual(
        MonitorSlot.Primary,
        SplitOrientation.Horizontal,
        [new RoleId("one"), new RoleId("two"), new RoleId("three"), new RoleId("four")]);
}
