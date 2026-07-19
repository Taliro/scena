using Scena.AgentControl.Snapshots;
using Scena.Desktop.Tests.WorkflowExecution.Fakes;
using Scena.Desktop.WorkflowExecution;
using Scena.Desktop.WorkflowExecution.Matching;
using Scena.Desktop.WorkflowExecution.Monitors;
using Scena.Desktop.WorkflowExecution.Planning;
using Scena.Desktop.WorkflowExecution.Projection;
using Scena.Desktop.WorkflowExecution.Resolution;
using Scena.Layouts.Presets;
using Scena.Workflows.Identity;
using Scena.Workflows.Interventions;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;
using Scena.Workflows.Programs;

namespace Scena.Desktop.Tests.WorkflowExecution;

public sealed class WorkflowExecutorTests
{
    [Fact]
    public async Task AppliesPersistentRolesWithoutAssigningAnInterventionOrWindowTwice()
    {
        string executablePath = Path.GetFullPath(@"C:\Apps\Editor.exe");
        WorkflowRole first = Role("First", executablePath, 0, 1);
        WorkflowRole second = Role("Second", executablePath, 1, 3);
        WorkflowRole intervention = Role("Temporary", executablePath, 2, 1)
            .AsIntervention(new KeyboardShortcut(ShortcutModifiers.Control, "T"));
        DesktopSnapshot snapshot = Snapshot(
            [Window("0x1", executablePath), Window("0x2", executablePath), Window("0x3", executablePath)],
            [PrimaryMonitor()]);
        SequenceDesktopSnapshotReader reader = new(snapshot);
        RecordingProgramLauncher launcher = new();
        RecordingWindowMover mover = new();
        WorkflowExecutor executor = CreateExecutor(reader, launcher, mover);
        Workflow workflow = new(WorkflowId.New(), new WorkflowName("Development"), [first, second, intervention]);

        WorkflowExecutionResult result = await executor.ApplyAsync(workflow);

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
        WorkflowRole role = Role("Notes", executablePath, 0, 1);
        DesktopSnapshot empty = Snapshot([], [PrimaryMonitor()]);
        DesktopSnapshot ready = Snapshot([Window("0x9", executablePath)], [PrimaryMonitor()]);
        SequenceDesktopSnapshotReader reader = new(empty, ready);
        RecordingProgramLauncher launcher = new();
        RecordingWindowMover mover = new();
        WorkflowExecutor executor = CreateExecutor(reader, launcher, mover);

        WorkflowExecutionResult result = await executor.ApplyAsync(
            new Workflow(WorkflowId.New(), new WorkflowName("Notes"), [role]));

        Assert.Equal([executablePath], launcher.Targets);
        Assert.Single(mover.Movements);
        Assert.Equal(1, result.MovedCount);
        Assert.Equal(0, result.MissingCount);
    }

    [Fact]
    public async Task ReportsARoleWhoseMonitorCannotBeResolved()
    {
        string executablePath = Path.GetFullPath(@"C:\Apps\Notes.exe");
        WorkflowRole role = Role("Notes", executablePath, 0, 1);
        DesktopSnapshot snapshot = Snapshot([Window("0x9", executablePath)], []);
        SequenceDesktopSnapshotReader reader = new(snapshot);
        RecordingProgramLauncher launcher = new();
        RecordingWindowMover mover = new();
        WorkflowExecutor executor = CreateExecutor(reader, launcher, mover);

        WorkflowExecutionResult result = await executor.ApplyAsync(
            new Workflow(WorkflowId.New(), new WorkflowName("Notes"), [role]));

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
        WorkflowExecutor executor = CreateExecutor(reader, launcher, mover);
        Workflow workflow = new(
            WorkflowId.New(),
            new WorkflowName("Development"),
            [Role("First", executablePath, 0, 1), Role("Second", executablePath, 1, 1)]);

        WorkflowExecutionResult result = await executor.ApplyAsync(workflow);

        Assert.Equal(2, mover.Movements.Count);
        WorkflowMoveTarget applied = Assert.Single(result.AppliedTargets);
        Assert.Equal("0x2", applied.Handle);
        Assert.Equal(1, result.MovedCount);
    }

    private static WorkflowExecutor CreateExecutor(
        SequenceDesktopSnapshotReader reader,
        RecordingProgramLauncher launcher,
        RecordingWindowMover mover)
    {
        PollingWorkflowWindowResolver resolver = new(reader, new ProgramWindowMatchStrategy(), launcher);
        WorkflowExecutionPlanner planner = new(
            new WorkspaceMonitorResolutionStrategy(new MonitorResolutionStrategy()),
            new WeightedWorkflowBoundsProjector(new LayoutPresetProjector()));
        return new WorkflowExecutor(reader, resolver, planner, mover);
    }

    private static WorkflowRole Role(string name, string executablePath, int order, double weight) =>
        new(
            WorkflowRoleId.New(),
            new WorkflowRoleName(name),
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
