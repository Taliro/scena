using Scena.AgentControl.Snapshots;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.Tests.Interventions.Runtime.Fakes;
using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Desktop.WorkspaceExecution.Transitions;
using Scena.Workspaces.Identity;

namespace Scena.Desktop.Tests.WorkspaceExecution.Transitions;

public sealed class ExclusiveWorkspaceWindowTransitionTests
{
    [Fact]
    public async Task SwitchingWorkspacesHidesOnlyThePreviousTargets()
    {
        RecordingWindowControls controls = new("editor");
        RecordingWindowFocus focus = new();
        using ExclusiveWorkspaceWindowTransition transition = new(
            controls,
            controls,
            focus,
            NullDiagnosticLogger.Instance);

        await transition.SwitchAsync(WorkspaceA, [Target("A")]);
        await transition.SwitchAsync(WorkspaceB, [Target("B")]);

        Assert.Equal(["A"], controls.HiddenHandles);
        Assert.Equal(["A", "B"], focus.Handles);
    }

    [Fact]
    public async Task ReturningToAWorkspaceKeepsItsWindowOutOfTheHiddenRestoreSet()
    {
        RecordingWindowControls controls = new("editor");
        using ExclusiveWorkspaceWindowTransition transition = new(
            controls,
            controls,
            new RecordingWindowFocus(),
            NullDiagnosticLogger.Instance);

        await transition.SwitchAsync(WorkspaceA, [Target("A")]);
        await transition.SwitchAsync(WorkspaceB, [Target("B")]);
        await transition.PrepareAsync(WorkspaceA);
        await transition.SwitchAsync(WorkspaceA, [Target("A")]);
        await transition.RestoreAllAsync();

        Assert.Equal(["A", "B"], controls.HiddenHandles);
        Assert.Equal(["A", "B"], controls.ActivationRequests);
    }

    [Fact]
    public async Task PreparingAPreviouslyAppliedWorkspaceRestoresItsKnownHandlesBeforeResolution()
    {
        RecordingWindowControls controls = new("editor");
        using ExclusiveWorkspaceWindowTransition transition = new(
            controls,
            controls,
            new RecordingWindowFocus(),
            NullDiagnosticLogger.Instance);

        await transition.SwitchAsync(WorkspaceA, [Target("A")]);
        await transition.SwitchAsync(WorkspaceB, [Target("B")]);
        await transition.PrepareAsync(WorkspaceA);

        Assert.Equal(["A"], controls.ActivationRequests);
    }

    [Fact]
    public async Task CancellingAPreparedSwitchHidesTheRestoredWindowAgain()
    {
        RecordingWindowControls controls = new("editor");
        using ExclusiveWorkspaceWindowTransition transition = new(
            controls,
            controls,
            new RecordingWindowFocus(),
            NullDiagnosticLogger.Instance);

        await transition.SwitchAsync(WorkspaceA, [Target("A")]);
        await transition.SwitchAsync(WorkspaceB, [Target("B")]);
        await transition.PrepareAsync(WorkspaceA);
        await transition.CancelPreparationAsync();

        Assert.Equal(["A", "A"], controls.HiddenHandles);
    }

    private static readonly WorkspaceId WorkspaceA = new(Guid.Parse("AAAAAAAA-AAAA-AAAA-AAAA-AAAAAAAAAAAA"));
    private static readonly WorkspaceId WorkspaceB = new(Guid.Parse("BBBBBBBB-BBBB-BBBB-BBBB-BBBBBBBBBBBB"));

    private static WorkspaceMoveTarget Target(string handle) => new(
        handle,
        new WindowBounds(0, 0, 1920, 1080),
        handle);

    private sealed class RecordingWindowFocus : IWorkspaceWindowFocus
    {
        public List<string> Handles { get; } = [];

        public bool BringToForeground(string handle)
        {
            Handles.Add(handle);
            return true;
        }
    }
}
