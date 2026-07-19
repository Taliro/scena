using Scena.AgentControl.Snapshots;
using Scena.Desktop.Interventions.Runtime;
using Scena.Desktop.Interventions.Runtime.Matching;
using Scena.Desktop.Tests.Interventions.Runtime.Fakes;
using Scena.Desktop.Tests.WorkspaceExecution.Fakes;
using Scena.Desktop.WorkspaceExecution.Matching;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Tests.Interventions.Runtime;

public sealed class InterventionControllerTests
{
    [Fact]
    public async Task RejectsAPersistentWorkspaceRole()
    {
        WorkspaceRole role = PersistentRole("Notes", @"C:\Apps\Notes.exe");
        RecordingWindowControls controls = new("base");
        using InterventionController controller = CreateController(
            new SequenceDesktopSnapshotReader(Snapshot()),
            controls,
            new RecordingProgramLauncher());

        await Assert.ThrowsAsync<ArgumentException>(() => controller.ToggleAsync(role));
    }

    [Fact]
    public async Task TogglesAHiddenInterventionAndRestoresTheExactPreviousWindow()
    {
        WorkspaceRole role = InterventionRole("Teams", @"C:\Apps\Teams.exe", "T");
        SequenceDesktopSnapshotReader reader = new(Snapshot(Window("teams", role.Program.ExecutablePath!)));
        RecordingWindowControls controls = new("editor");
        using InterventionController controller = CreateController(
            reader,
            controls,
            new RecordingProgramLauncher());

        InterventionToggleResult opened = await controller.ToggleAsync(role);
        InterventionToggleResult closed = await controller.ToggleAsync(role);
        InterventionToggleResult reopened = await controller.ToggleAsync(role);

        Assert.Equal(InterventionToggleOutcome.Opened, opened.Outcome);
        Assert.Equal(InterventionToggleOutcome.Closed, closed.Outcome);
        Assert.Equal(InterventionToggleOutcome.Opened, reopened.Outcome);
        Assert.Equal(["teams"], controls.HiddenHandles);
        Assert.Equal(["teams", "editor", "teams"], controls.ActivationRequests);
        Assert.Equal("teams", controls.ActiveHandle);
        Assert.Equal("teams", reopened.Handle);
    }

    [Fact]
    public async Task ActivatingAnOpenInterventionSelectsItWithoutHidingIt()
    {
        WorkspaceRole role = InterventionRole("Teams", @"C:\Apps\Teams.exe", "T");
        RecordingWindowControls controls = new("editor");
        using InterventionController controller = CreateController(
            new SequenceDesktopSnapshotReader(Snapshot(Window("teams", role.Program.ExecutablePath!))),
            controls,
            new RecordingProgramLauncher());

        await controller.ToggleAsync(role);
        InterventionToggleResult selected = await controller.ActivateAsync(role);

        Assert.Equal(InterventionToggleOutcome.Opened, selected.Outcome);
        Assert.Equal("teams", selected.Handle);
        Assert.Empty(controls.HiddenHandles);
        Assert.Equal(["teams", "teams"], controls.ActivationRequests);
        Assert.Equal("teams", controls.ActiveHandle);
    }

    [Fact]
    public async Task TogglingADeeperRoleUnwindsTheNestedStackThroughThatRole()
    {
        WorkspaceRole first = InterventionRole("First", @"C:\Apps\First.exe", "1");
        WorkspaceRole second = InterventionRole("Second", @"C:\Apps\Second.exe", "2");
        WorkspaceRole third = InterventionRole("Third", @"C:\Apps\Third.exe", "3");
        DesktopSnapshot snapshot = Snapshot(
            Window("first", first.Program.ExecutablePath!),
            Window("second", second.Program.ExecutablePath!),
            Window("third", third.Program.ExecutablePath!));
        RecordingWindowControls controls = new("editor");
        using InterventionController controller = CreateController(
            new SequenceDesktopSnapshotReader(snapshot),
            controls,
            new RecordingProgramLauncher());

        await controller.ToggleAsync(first);
        await controller.ToggleAsync(second);
        await controller.ToggleAsync(third);
        InterventionToggleResult result = await controller.ToggleAsync(second);

        Assert.Equal(InterventionToggleOutcome.Closed, result.Outcome);
        Assert.Equal(["third", "second"], controls.HiddenHandles);
        Assert.Equal(
            ["first", "second", "third", "second", "first"],
            controls.ActivationRequests);
        Assert.Equal("first", controls.ActiveHandle);
    }

    [Fact]
    public async Task LaunchesAndPollsWhenNoMatchingWindowExistsYet()
    {
        WorkspaceRole role = InterventionRole("Obsidian", @"C:\Apps\Obsidian.exe", "O");
        SequenceDesktopSnapshotReader reader = new(
            Snapshot(),
            Snapshot(Window("obsidian", role.Program.ExecutablePath!)));
        RecordingProgramLauncher launcher = new();
        RecordingWindowControls controls = new("editor");
        using InterventionController controller = CreateController(reader, controls, launcher);

        InterventionToggleResult result = await controller.ToggleAsync(role);

        Assert.Equal(InterventionToggleOutcome.Opened, result.Outcome);
        Assert.Equal([role.Program.LaunchTarget], launcher.Targets);
        Assert.Equal(["obsidian"], controls.ActivationRequests);
    }

    [Fact]
    public async Task ClearsAStaleCachedHandleAndResolvesTheRoleOnceMore()
    {
        WorkspaceRole role = InterventionRole("Explorer", @"C:\Windows\explorer.exe", "E");
        SequenceDesktopSnapshotReader reader = new(
            Snapshot(Window("old", role.Program.ExecutablePath!)),
            Snapshot(Window("new", role.Program.ExecutablePath!)));
        RecordingWindowControls controls = new("editor");
        using InterventionController controller = CreateController(
            reader,
            controls,
            new RecordingProgramLauncher());

        await controller.ToggleAsync(role);
        await controller.ToggleAsync(role);
        controls.FailNextActivation("old");
        InterventionToggleResult reopened = await controller.ToggleAsync(role);

        Assert.Equal(InterventionToggleOutcome.Opened, reopened.Outcome);
        Assert.Equal("new", reopened.Handle);
        Assert.Equal(["old", "editor", "old", "new"], controls.ActivationRequests);
    }

    [Fact]
    public async Task CloseAllUnwindsEveryIntervention()
    {
        WorkspaceRole first = InterventionRole("First", @"C:\Apps\First.exe", "1");
        WorkspaceRole second = InterventionRole("Second", @"C:\Apps\Second.exe", "2");
        DesktopSnapshot snapshot = Snapshot(
            Window("first", first.Program.ExecutablePath!),
            Window("second", second.Program.ExecutablePath!));
        RecordingWindowControls controls = new("editor");
        using InterventionController controller = CreateController(
            new SequenceDesktopSnapshotReader(snapshot),
            controls,
            new RecordingProgramLauncher());

        await controller.ToggleAsync(first);
        await controller.ToggleAsync(second);
        await controller.CloseAllAsync();

        Assert.Equal(["second", "first"], controls.HiddenHandles);
        Assert.Equal("editor", controls.ActiveHandle);
    }

    [Fact]
    public async Task RestoreAllMakesEveryCachedInterventionReachableBeforeShutdown()
    {
        WorkspaceRole first = InterventionRole("First", @"C:\Apps\First.exe", "1");
        WorkspaceRole second = InterventionRole("Second", @"C:\Apps\Second.exe", "2");
        RecordingWindowControls controls = new("editor");
        using InterventionController controller = CreateController(
            new SequenceDesktopSnapshotReader(Snapshot(
                Window("first", first.Program.ExecutablePath!),
                Window("second", second.Program.ExecutablePath!))),
            controls,
            new RecordingProgramLauncher());

        await controller.ToggleAsync(first);
        await controller.ToggleAsync(second);
        await controller.RestoreAllAsync();

        Assert.Equal(["second", "first"], controls.HiddenHandles);
        Assert.Equal(
            ["first", "second", "first", "editor", "first", "second"],
            controls.ActivationRequests);
        Assert.Equal("second", controls.ActiveHandle);
    }

    private static InterventionController CreateController(
        SequenceDesktopSnapshotReader reader,
        RecordingWindowControls controls,
        RecordingProgramLauncher launcher) =>
        new(
            reader,
            controls,
            controls,
            launcher,
            new InterventionWindowMatchStrategy(new ProgramWindowMatchStrategy()));

    private static WorkspaceRole InterventionRole(string name, string executablePath, string key) =>
        PersistentRole(name, executablePath)
            .AsIntervention(new KeyboardShortcut(ShortcutModifiers.Control, key));

    private static WorkspaceRole PersistentRole(string name, string executablePath) =>
        new(
            WorkspaceRoleId.New(),
            new WorkspaceRoleName(name),
            new ProgramReference(new ProgramId($"program-{name}"), name, executablePath, ProgramOrigin.Installed),
            new PlacementPreference(
                MonitorTarget.Primary,
                new LayoutSlotId("main"),
                0,
                SplitOrientation.Horizontal,
                1));

    private static WindowSnapshot Window(string handle, string executablePath) =>
        new(handle, 1, executablePath, "Window", "Class", new WindowBounds(0, 0, 100, 100), true);

    private static DesktopSnapshot Snapshot(params WindowSnapshot[] windows) =>
        new(1, [], windows);
}
