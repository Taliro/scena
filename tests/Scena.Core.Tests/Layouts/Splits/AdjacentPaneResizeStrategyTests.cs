using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;
using Scena.Layouts.Split.Resizing;
using Scena.Scenes.Model;

namespace Scena.Core.Tests.Layouts.Splits;

public sealed class AdjacentPaneResizeStrategyTests
{
    [Fact]
    public void ResizeOnlyChangesPanesSharingTheDivider()
    {
        AdaptiveSplitLayout layout = CreateLayout(0.3m, 0.4m, 0.3m);

        SplitResizeResult result = new AdjacentPaneResizeStrategy().Resize(layout, 0, 0.15m);

        Assert.Equal([0.45m, 0.25m, 0.3m], result.Layout.Panes.Select(pane => pane.Extent));
        Assert.Equal(0.15m, result.AppliedDelta);
        Assert.False(result.WasClamped);
        Assert.Equal(1m, result.Layout.Panes.Sum(pane => pane.Extent));
    }

    [Fact]
    public void ResizeClampsAtTheTrailingPaneMinimum()
    {
        AdaptiveSplitLayout layout = CreateLayout(0.3m, 0.4m, 0.3m);

        SplitResizeResult result = new AdjacentPaneResizeStrategy().Resize(layout, 0, 0.8m);

        Assert.Equal([0.6m, 0.1m, 0.3m], result.Layout.Panes.Select(pane => pane.Extent));
        Assert.Equal(0.3m, result.AppliedDelta);
        Assert.True(result.WasClamped);
    }

    [Fact]
    public void ResizeRejectsAnIndexWithoutAnAdjacentPane()
    {
        AdaptiveSplitLayout layout = CreateLayout(0.5m, 0.5m);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new AdjacentPaneResizeStrategy().Resize(layout, 1, 0.1m));
    }

    private static AdaptiveSplitLayout CreateLayout(params decimal[] extents) => new(
        MonitorSlot.Primary,
        SplitOrientation.Horizontal,
        extents.Select((extent, index) => new SplitPane(new RoleId($"role-{index}"), extent)).ToArray());
}
