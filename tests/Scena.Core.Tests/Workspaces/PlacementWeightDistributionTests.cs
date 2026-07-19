using Scena.Workspaces.Placement.Weights;

namespace Scena.Core.Tests.Workspaces;

public sealed class PlacementWeightDistributionTests
{
    [Fact]
    public void PreservesUnconstrainedWeightRatios()
    {
        PlacementWeightDistribution distribution = PlacementWeightDistribution.Create([1D, 3D]);

        Assert.Equal([0.25m, 0.75m], distribution.Extents);
        Assert.Equal(0.10m, distribution.MinimumExtent);
    }

    [Fact]
    public void ClampsSmallPanesAndRedistributesTheirRemainderProportionally()
    {
        PlacementWeightDistribution distribution = PlacementWeightDistribution.Create([0.01D, 0.09D, 0.90D]);

        Assert.Equal([0.10m, 0.10m, 0.80m], distribution.Extents);
        Assert.Equal(1m, distribution.Extents.Sum());
    }

    [Fact]
    public void RecreatingADraggedDistributionKeepsTheSameExtents()
    {
        PlacementWeightDistribution dragged = PlacementWeightDistribution.Create([0.2375D, 0.5125D, 0.25D]);

        PlacementWeightDistribution recreated = PlacementWeightDistribution.Create(
            dragged.Extents.Select(decimal.ToDouble));

        Assert.Equal(dragged.Extents, recreated.Extents);
    }

    [Fact]
    public void ManyPanesReceiveAFeasibleMinimumAndStillTotalExactlyOne()
    {
        PlacementWeightDistribution distribution = PlacementWeightDistribution.Create(
            Enumerable.Repeat(1D, 12));

        Assert.Equal(0.5m / 12m, distribution.MinimumExtent);
        Assert.All(distribution.Extents, extent => Assert.True(extent >= distribution.MinimumExtent));
        Assert.Equal(1m, distribution.Extents.Sum());
    }
}
