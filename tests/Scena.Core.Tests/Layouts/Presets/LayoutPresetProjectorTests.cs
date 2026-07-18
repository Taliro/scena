using Scena.Layouts.Model;
using Scena.Layouts.Presets;

namespace Scena.Core.Tests.Layouts.Presets;

public sealed class LayoutPresetProjectorTests
{
    private readonly LayoutPresetProjector _projector = new();

    [Fact]
    public void GridWithFourApplicationsCreatesAVisualCross()
    {
        IReadOnlyList<NormalizedBounds> panes = _projector.Project(
            LayoutPresetKind.Grid,
            [1D, 1D, 1D, 1D]);

        Assert.Equal(new NormalizedBounds(0D, 0D, 0.5D, 0.5D), panes[0]);
        Assert.Equal(new NormalizedBounds(0.5D, 0D, 0.5D, 0.5D), panes[1]);
        Assert.Equal(new NormalizedBounds(0D, 0.5D, 0.5D, 0.5D), panes[2]);
        Assert.Equal(new NormalizedBounds(0.5D, 0.5D, 0.5D, 0.5D), panes[3]);
    }

    [Fact]
    public void MainLeftKeepsTheFirstApplicationLargeAndStacksTheOthers()
    {
        IReadOnlyList<NormalizedBounds> panes = _projector.Project(
            LayoutPresetKind.MainLeft,
            [1D, 1D, 1D]);

        Assert.Equal(new NormalizedBounds(0D, 0D, 0.6D, 1D), panes[0]);
        Assert.Equal(new NormalizedBounds(0.6D, 0D, 0.4D, 0.5D), panes[1]);
        Assert.Equal(new NormalizedBounds(0.6D, 0.5D, 0.4D, 0.5D), panes[2]);
    }

    [Fact]
    public void ColumnsRespectTheRelativeApplicationSizes()
    {
        IReadOnlyList<NormalizedBounds> panes = _projector.Project(
            LayoutPresetKind.Columns,
            [1D, 3D]);

        Assert.Equal(new NormalizedBounds(0D, 0D, 0.25D, 1D), panes[0]);
        Assert.Equal(new NormalizedBounds(0.25D, 0D, 0.75D, 1D), panes[1]);
    }
}
