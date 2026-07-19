using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkspaceExecution.Monitors;
using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Desktop.WorkspaceExecution.Projection;
using Scena.Desktop.WorkspaceExecution.Resolution;
using Scena.Layouts.Presets;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Tests.WorkspaceExecution;

public sealed class WorkspaceExecutionPlannerTests
{
    [Fact]
    public void OneMonitorMergesAllFallbackAssignmentsWithoutOverlap()
    {
        MonitorSnapshot primary = Monitor("primary-id", "DISPLAY-P", 10, 20, 1000, 600, true);
        WorkspaceWindowResolution resolution = Resolution(
            [primary],
            Assignment("Primary", MonitorTarget.Primary, 0, SplitOrientation.Horizontal, 1),
            Assignment("Secondary", new MonitorTarget("secondary"), 1, SplitOrientation.Vertical, 1),
            Assignment("Tertiary", new MonitorTarget("tertiary"), 2, SplitOrientation.Vertical, 2));

        WorkspaceExecutionPlan plan = CreatePlanner().Create(resolution);

        Assert.Empty(plan.MissingRoles);
        Assert.Equal(
            [
                new WindowBounds(10, 20, 250, 600),
                new WindowBounds(260, 20, 250, 600),
                new WindowBounds(510, 20, 500, 600),
            ],
            plan.Targets.Select(target => target.Bounds));
    }

    [Fact]
    public void TwoMonitorsMergeTertiaryIntoSecondaryAndUseFirstOrderedOrientation()
    {
        MonitorSnapshot primary = Monitor("primary-id", "DISPLAY-P", 0, 0, 1000, 700, true);
        MonitorSnapshot secondary = Monitor("secondary-id", "DISPLAY-S", 1000, 0, 800, 900, false);
        WorkspaceWindowResolution resolution = Resolution(
            [secondary, primary],
            Assignment("Primary", MonitorTarget.Primary, 0, SplitOrientation.Horizontal, 1),
            Assignment("Secondary", new MonitorTarget("secondary"), 0, SplitOrientation.Vertical, 1),
            Assignment("Tertiary", new MonitorTarget("tertiary"), 1, SplitOrientation.Horizontal, 3));

        WorkspaceExecutionPlan plan = CreatePlanner().Create(resolution);

        Assert.Empty(plan.MissingRoles);
        Assert.Equal(new WindowBounds(0, 0, 1000, 700), plan.Targets[0].Bounds);
        Assert.Equal(new WindowBounds(1000, 0, 800, 225), plan.Targets[1].Bounds);
        Assert.Equal(new WindowBounds(1000, 225, 800, 675), plan.Targets[2].Bounds);
    }

    [Fact]
    public void ThreeMonitorsKeepEachAssignmentOnItsRequestedWorkArea()
    {
        MonitorSnapshot primary = Monitor("primary-id", "DISPLAY-P", 0, 0, 1000, 700, true);
        MonitorSnapshot secondary = Monitor("secondary-id", "DISPLAY-S", -900, 0, 900, 800, false);
        MonitorSnapshot tertiary = Monitor("tertiary-id", "DISPLAY-T", 1000, 0, 1200, 900, false);
        WorkspaceWindowResolution resolution = Resolution(
            [tertiary, primary, secondary],
            Assignment("Primary", MonitorTarget.Primary, 0, SplitOrientation.Horizontal, 1),
            Assignment("Secondary", new MonitorTarget("secondary"), 0, SplitOrientation.Vertical, 1),
            Assignment("Tertiary", new MonitorTarget("tertiary"), 0, SplitOrientation.Horizontal, 1));

        WorkspaceExecutionPlan plan = CreatePlanner().Create(resolution);

        Assert.Empty(plan.MissingRoles);
        Assert.Equal(
            [
                new WindowBounds(0, 0, 1000, 700),
                new WindowBounds(-900, 0, 900, 800),
                new WindowBounds(1000, 0, 1200, 900),
            ],
            plan.Targets.Select(target => target.Bounds));
    }

    [Fact]
    public void StaleMonitorUsesTheUnoccupiedDisplayInsteadOfSplittingThePrimaryDisplay()
    {
        MonitorSnapshot primary = Monitor("primary-id", @"\\.\DISPLAY2", 0, 0, 3440, 1440, true);
        MonitorSnapshot secondary = Monitor("secondary-id", @"\\.\DISPLAY1", -1920, 0, 1920, 1080, false);
        WorkspaceWindowResolution resolution = Resolution(
            [primary, secondary],
            Assignment("Legacy", new MonitorTarget("0x10001"), 0, SplitOrientation.Vertical, 1),
            Assignment("Current", new MonitorTarget(@"\\.\DISPLAY2"), 1, SplitOrientation.Vertical, 1));

        WorkspaceExecutionPlan plan = CreatePlanner().Create(resolution);

        Assert.Equal(new WindowBounds(-1920, 0, 1920, 1080), plan.Targets[0].Bounds);
        Assert.Equal(new WindowBounds(0, 0, 3440, 1440), plan.Targets[1].Bounds);
    }

    private static WorkspaceExecutionPlanner CreatePlanner() => new(
        new WorkspaceMonitorResolutionStrategy(new MonitorResolutionStrategy()),
        new WeightedWorkspaceBoundsProjector(new LayoutPresetProjector()));

    private static WorkspaceWindowResolution Resolution(
        IReadOnlyList<MonitorSnapshot> monitors,
        params WorkspaceWindowAssignment[] assignments) => new(assignments, [], monitors);

    private static WorkspaceWindowAssignment Assignment(
        string name,
        MonitorTarget monitor,
        int order,
        SplitOrientation orientation,
        double weight)
    {
        WorkspaceRole role = new(
            WorkspaceRoleId.New(),
            new WorkspaceRoleName(name),
            new ProgramReference(new ProgramId($"program-{name}"), name, $@"C:\{name}.exe", ProgramOrigin.Installed),
            new PlacementPreference(monitor, new LayoutSlotId("main"), order, orientation, weight));
        return new WorkspaceWindowAssignment(
            role,
            new WindowSnapshot(
                $"handle-{name}",
                1,
                role.Program.ExecutablePath!,
                name,
                "Class",
                new WindowBounds(0, 0, 1, 1),
                true));
    }

    private static MonitorSnapshot Monitor(
        string id,
        string name,
        int left,
        int top,
        int width,
        int height,
        bool primary) => new(
            id,
            name,
            new WindowBounds(left, top, width, height),
            new WindowBounds(left, top, width, height),
            primary);
}
