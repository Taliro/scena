using Scena.AgentControl.Snapshots;
using Scena.Desktop.Tests.WorkspaceExecution.Fakes;
using Scena.Desktop.WorkspaceExecution;
using Scena.Desktop.WorkspaceExecution.Matching;
using Scena.Desktop.WorkspaceExecution.Monitors;
using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Desktop.WorkspaceExecution.Projection;
using Scena.Desktop.WorkspaceExecution.Resolution;
using Scena.Layouts.Presets;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Tests.WorkspaceExecution;

public sealed class WorkspaceExecutorTests
{
    [Fact]
    public async Task AppliesPersistentRolesWithoutAssigningAnInterventionOrWindowTwice()
    {
        string executablePath = Path.GetFullPath(@"C:\Apps\Editor.exe");
        WorkspaceRole first = Role("First", executablePath, 0, 1);
        WorkspaceRole second = Role("Second", executablePath, 1, 3);
        WorkspaceRole intervention = Role("Temporary", executablePath, 2, 1)
            .AsIntervention(new KeyboardShortcut(ShortcutModifiers.Control, "T"));
        DesktopSnapshot snapshot = Snapshot(
            [Window("0x1", executablePath), Window("0x2", executablePath), Window("0x3", executablePath)],
            [PrimaryMonitor()]);
        SequenceDesktopSnapshotReader reader = new(snapshot);
        RecordingProgramLauncher launcher = new();
        RecordingWindowMover mover = new();
        WorkspaceExecutor executor = CreateExecutor(reader, launcher, mover);
        Workspace workspace = new(WorkspaceId.New(), new WorkspaceName("Development"), [first, second, intervention]);

        WorkspaceExecutionResult result = await executor.ApplyAsync(workspace);

        Assert.Equal(2, result.MovedCount);
        Assert.Equal(["0x1", "0x2"], result.AppliedTargets.Select(target => target.Handle));
        Assert.Equal(0, result.MissingCount);
        Assert.Empty(launcher.Targets);
        Assert.Equal(["0x1", "0x2"], mover.Movements.Select(movement => movement.Handle));
        Assert.Equal(new WindowBounds(0, 0, 480, 1040), mover.Movements[0].Bounds);
        Assert.Equal(new WindowBounds(480, 0, 1440, 1040), mover.Movements[1].Bounds);
    }

    [Fact]
    public async Task LaunchesAMissingProgramAndPollsUntilItsWindowAppears()
    {
        string executablePath = Path.GetFullPath(@"C:\Apps\Notes.exe");
        WorkspaceRole role = Role("Notes", executablePath, 0, 1);
        DesktopSnapshot empty = Snapshot([], [PrimaryMonitor()]);
        DesktopSnapshot ready = Snapshot([Window("0x9", executablePath)], [PrimaryMonitor()]);
        SequenceDesktopSnapshotReader reader = new(empty, ready);
        RecordingProgramLauncher launcher = new();
        RecordingWindowMover mover = new();
        WorkspaceExecutor executor = CreateExecutor(reader, launcher, mover);

        WorkspaceExecutionResult result = await executor.ApplyAsync(
            new Workspace(WorkspaceId.New(), new WorkspaceName("Notes"), [role]));

        Assert.Equal([executablePath], launcher.Targets);
        Assert.Single(mover.Movements);
        Assert.Equal(1, result.MovedCount);
        Assert.Equal(0, result.MissingCount);
    }

    [Fact]
    public async Task ReportsARoleWhoseMonitorCannotBeResolved()
    {
        string executablePath = Path.GetFullPath(@"C:\Apps\Notes.exe");
        WorkspaceRole role = Role("Notes", executablePath, 0, 1);
        DesktopSnapshot snapshot = Snapshot([Window("0x9", executablePath)], []);
        SequenceDesktopSnapshotReader reader = new(snapshot);
        RecordingProgramLauncher launcher = new();
        RecordingWindowMover mover = new();
        WorkspaceExecutor executor = CreateExecutor(reader, launcher, mover);

        WorkspaceExecutionResult result = await executor.ApplyAsync(
            new Workspace(WorkspaceId.New(), new WorkspaceName("Notes"), [role]));

        Assert.Equal(0, result.MovedCount);
        Assert.Equal(["Notes"], result.MissingRoles);
        Assert.Empty(mover.Movements);
    }

    [Fact]
    public async Task ExposesOnlyTargetsConfirmedByTheBatchMover()
    {
        string executablePath = Path.GetFullPath(@"C:\Apps\Editor.exe");
        DesktopSnapshot snapshot = Snapshot(
            [Window("0x1", executablePath), Window("0x2", executablePath)],
            [PrimaryMonitor()]);
        SequenceDesktopSnapshotReader reader = new(snapshot);
        RecordingProgramLauncher launcher = new();
        RecordingWindowMover mover = new()
        {
            ShouldReportMovement = request => request.Handle == "0x2",
        };
        WorkspaceExecutor executor = CreateExecutor(reader, launcher, mover);
        Workspace workspace = new(
            WorkspaceId.New(),
            new WorkspaceName("Development"),
            [Role("First", executablePath, 0, 1), Role("Second", executablePath, 1, 1)]);

        WorkspaceExecutionResult result = await executor.ApplyAsync(workspace);

        Assert.Equal(2, mover.Movements.Count);
        WorkspaceMoveTarget applied = Assert.Single(result.AppliedTargets);
        Assert.Equal("0x2", applied.Handle);
        Assert.Equal(1, result.MovedCount);
    }

    private static WorkspaceExecutor CreateExecutor(
        SequenceDesktopSnapshotReader reader,
        RecordingProgramLauncher launcher,
        RecordingWindowMover mover)
    {
        PollingWorkspaceWindowResolver resolver = new(reader, new ProgramWindowMatchStrategy(), launcher);
        WorkspaceExecutionPlanner planner = new(
            new WorkspaceMonitorResolutionStrategy(new MonitorResolutionStrategy()),
            new WeightedWorkspaceBoundsProjector(new LayoutPresetProjector()));
        return new WorkspaceExecutor(reader, resolver, planner, mover);
    }

    private static WorkspaceRole Role(string name, string executablePath, int order, double weight) =>
        new(
            WorkspaceRoleId.New(),
            new WorkspaceRoleName(name),
            new ProgramReference(new ProgramId($"program-{name}"), name, executablePath, ProgramOrigin.Installed),
            new PlacementPreference(
                MonitorTarget.Primary,
                new LayoutSlotId("main"),
                order,
                SplitOrientation.Horizontal,
                weight));

    private static WindowSnapshot Window(string handle, string executablePath) =>
        new(handle, 1, executablePath, "Window", "Class", new WindowBounds(0, 0, 100, 100), true);

    private static MonitorSnapshot PrimaryMonitor() =>
        new(
            "primary-id",
            "DISPLAY-P",
            new WindowBounds(0, 0, 1920, 1080),
            new WindowBounds(0, 0, 1920, 1040),
            true);

    private static DesktopSnapshot Snapshot(
        IReadOnlyList<WindowSnapshot> windows,
        IReadOnlyList<MonitorSnapshot> monitors) => new(1, monitors, windows);
}
