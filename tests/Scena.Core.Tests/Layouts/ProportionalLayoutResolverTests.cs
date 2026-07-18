using Scena.Layouts.Model;
using Scena.Layouts.Resolution;
using Scena.Scenes.Model;

namespace Scena.Core.Tests.Layouts;

public sealed class ProportionalLayoutResolverTests
{
    [Fact]
    public void ResolveMapsNormalizedBoundsIntoMonitorPixels()
    {
        RoleId roleId = new("browser");
        SceneLayout layout = new(
            SceneId.New(),
            [new WindowPlacement(roleId, MonitorSlot.Secondary, new NormalizedBounds(0.5, 0, 0.5, 1))]);
        MonitorWorkArea monitor = new(MonitorSlot.Secondary, 1920, 40, 2560, 1400);

        ResolvedPlacement placement = Assert.Single(new ProportionalLayoutResolver().Resolve(layout, [monitor]));

        Assert.Equal(new ResolvedPlacement(roleId, 3200, 40, 1280, 1400, 0), placement);
    }

    [Fact]
    public void ResolveSkipsPlacementsForDisconnectedMonitors()
    {
        SceneLayout layout = new(
            SceneId.New(),
            [new WindowPlacement(new RoleId("teams"), MonitorSlot.Tertiary, new NormalizedBounds(0, 0, 1, 1))]);

        IReadOnlyList<ResolvedPlacement> result = new ProportionalLayoutResolver().Resolve(layout, []);

        Assert.Empty(result);
    }
}

