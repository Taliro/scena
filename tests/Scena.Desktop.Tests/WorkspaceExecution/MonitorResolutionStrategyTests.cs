using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkspaceExecution.Monitors;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.Tests.WorkspaceExecution;

public sealed class MonitorResolutionStrategyTests
{
    [Fact]
    public void ResolvesAliasesAndStableExactIdentifiers()
    {
        MonitorSnapshot left = Monitor("left-id", "DISPLAY-L", -1920, false);
        MonitorSnapshot primary = Monitor("primary-id", "DISPLAY-P", 0, true);
        MonitorSnapshot right = Monitor("right-id", "DISPLAY-R", 1920, false);
        MonitorSnapshot[] monitors = [left, right, primary];
        MonitorResolutionStrategy strategy = new();

        Assert.Same(primary, strategy.Resolve(MonitorTarget.Primary, monitors));
        Assert.Same(left, strategy.Resolve(new MonitorTarget("secondary"), monitors));
        Assert.Same(right, strategy.Resolve(new MonitorTarget("tertiary"), monitors));
        Assert.Same(right, strategy.Resolve(new MonitorTarget("display-r"), monitors));
    }

    [Fact]
    public void MissingOrdinalAliasesFallBackToTheClosestAvailableMonitor()
    {
        MonitorSnapshot primary = Monitor("primary-id", "DISPLAY-P", 0, true);
        MonitorSnapshot secondary = Monitor("secondary-id", "DISPLAY-S", 1920, false);
        MonitorResolutionStrategy strategy = new();

        Assert.Same(primary, strategy.Resolve(new MonitorTarget("secondary"), [primary]));
        Assert.Same(primary, strategy.Resolve(new MonitorTarget("tertiary"), [primary]));
        Assert.Same(secondary, strategy.Resolve(new MonitorTarget("tertiary"), [primary, secondary]));
    }

    [Fact]
    public void StaleNativeMonitorHandlesAreDeferredToWorkspaceLevelResolution()
    {
        MonitorSnapshot primary = Monitor("current-primary", @"\\.\DISPLAY1", 0, true);
        MonitorSnapshot secondary = Monitor("current-secondary", @"\\.\DISPLAY2", 1920, false);

        MonitorSnapshot? resolved = new MonitorResolutionStrategy().Resolve(
            new MonitorTarget("0x10001"),
            [secondary, primary]);

        Assert.Null(resolved);
    }

    private static MonitorSnapshot Monitor(string id, string name, int left, bool primary) =>
        new(
            id,
            name,
            new WindowBounds(left, 0, 1920, 1080),
            new WindowBounds(left, 0, 1920, 1040),
            primary);
}
