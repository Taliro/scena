using Scena.Workflows.Identity;
using Scena.Workflows.Interventions;
using Scena.Workflows.Matching;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;
using Scena.Workflows.Programs;

namespace Scena.Core.Tests.Workflows;

public sealed class WorkflowTests
{
    [Fact]
    public void WorkflowCanBeCreatedAndRenamedWithoutMutatingOriginal()
    {
        Workflow original = Workflow.Create(new WorkflowName("Development"));

        Workflow renamed = original.Rename(new WorkflowName("Project Scena"));

        Assert.Equal("Development", original.Name.Value);
        Assert.Equal("Project Scena", renamed.Name.Value);
        Assert.Equal(original.Id, renamed.Id);
    }

    [Theory]
    [InlineData(ProgramOrigin.Observed)]
    [InlineData(ProgramOrigin.Installed)]
    public void AnyDiscoveredProgramCanBecomeAWorkflowRole(ProgramOrigin origin)
    {
        ProgramReference program = CreateProgram(origin);
        PlacementPreference placement = new(
            new MonitorTarget("display-2"),
            new LayoutSlotId("right-pane"),
            2);
        WorkflowRole role = WorkflowRole.Create(new WorkflowRoleName("Reference"), program, placement);

        Workflow workflow = Workflow.Create(new WorkflowName("Development")).AddRole(role);

        WorkflowRole savedRole = Assert.Single(workflow.Roles);
        Assert.Equal(origin, savedRole.Program.Origin);
        Assert.Equal("display-2", savedRole.Placement.Monitor.Value);
        Assert.Equal("right-pane", savedRole.Placement.Slot.Value);
        Assert.Equal(2, savedRole.Placement.Order);
    }

    [Fact]
    public void AnyRoleCanBecomeATemporaryInterventionWithAChosenShortcut()
    {
        KeyboardShortcut shortcut = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, "o");
        WorkflowRole role = CreateRole("Notes", 0).AsIntervention(shortcut);

        Workflow workflow = Workflow.Create(new WorkflowName("Development")).AddRole(role);

        WorkflowRole intervention = Assert.Single(workflow.Roles);
        Assert.True(intervention.IsIntervention);
        Assert.Equal("Ctrl+Alt+O", intervention.Intervention!.Shortcut.ToString());
    }

    [Fact]
    public void WorkflowRejectsConflictingInterventionShortcuts()
    {
        KeyboardShortcut shortcut = new(ShortcutModifiers.Alt, "T");
        Workflow workflow = Workflow.Create(new WorkflowName("Development"))
            .AddRole(CreateRole("Chat", 0).AsIntervention(shortcut));

        Assert.Throws<ArgumentException>(() =>
            workflow.AddRole(CreateRole("Notes", 1).AsIntervention(shortcut)));
    }

    [Fact]
    public void WorkspaceShortcutSurvivesAggregateChangesAndCannotConflictWithAnIntervention()
    {
        KeyboardShortcut workspaceShortcut = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, "D");
        Workflow workflow = Workflow.Create(new WorkflowName("Development"))
            .WithShortcut(workspaceShortcut)
            .Rename(new WorkflowName("Development Scena"));

        Assert.Equal("Ctrl+Alt+D", workflow.Shortcut!.ToString());
        Assert.Throws<ArgumentException>(() =>
            workflow.AddRole(CreateRole("Discord", 0).AsIntervention(workspaceShortcut)));
    }

    [Fact]
    public void WorkflowRoleCanBeMovedAndChangedBackToPersistent()
    {
        WorkflowRole intervention = CreateRole("Files", 0)
            .AsIntervention(new KeyboardShortcut(ShortcutModifiers.Windows, "E"));
        PlacementPreference destination = new(
            MonitorTarget.Primary,
            new LayoutSlotId("left"),
            3);

        WorkflowRole updated = intervention.MoveTo(destination).AsPersistent();

        Assert.False(updated.IsIntervention);
        Assert.Equal(destination, updated.Placement);
    }

    [Fact]
    public void ProgramIdentityRetainsExecutableAndOptionalWindowMatcher()
    {
        WindowMatchCriteria matcher = new("Chrome_WidgetWin_1", "Scena documentation");
        ProgramReference program = new(
            new ProgramId("scena-docs"),
            "Scena documentation",
            @"C:\Program Files\Browser\browser.exe",
            ProgramOrigin.Observed,
            windowMatch: matcher);

        Assert.Equal(@"C:\Program Files\Browser\browser.exe", program.ExecutablePath);
        Assert.Equal("Chrome_WidgetWin_1", program.WindowMatch!.WindowClass);
        Assert.Equal("Scena documentation", program.WindowMatch.TitleContains);
    }

    [Fact]
    public void PlacementRetainsAdaptiveSplitOrientationOrderAndWeight()
    {
        PlacementPreference placement = new(
            MonitorTarget.Primary,
            new LayoutSlotId("main"),
            1,
            SplitOrientation.Vertical,
            1.75D);

        Assert.Equal(1, placement.Order);
        Assert.Equal(SplitOrientation.Vertical, placement.Orientation);
        Assert.Equal(1.75D, placement.Weight);
    }

    private static WorkflowRole CreateRole(string name, int order) =>
        WorkflowRole.Create(
            new WorkflowRoleName(name),
            CreateProgram(ProgramOrigin.Installed),
            new PlacementPreference(MonitorTarget.Primary, new LayoutSlotId("main"), order));

    private static ProgramReference CreateProgram(ProgramOrigin origin) =>
        new(
            new ProgramId($"{origin}-program"),
            "Test program",
            @"C:\Programs\test.exe",
            origin);
}
