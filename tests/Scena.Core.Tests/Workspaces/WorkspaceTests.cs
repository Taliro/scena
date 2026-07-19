using Scena.Workspaces.Identity;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;

namespace Scena.Core.Tests.Workspaces;

public sealed class WorkspaceTests
{
    [Fact]
    public void WorkspaceCanBeCreatedAndRenamedWithoutMutatingOriginal()
    {
        Workspace original = Workspace.Create(new WorkspaceName("Development"));

        Workspace renamed = original.Rename(new WorkspaceName("Project Scena"));

        Assert.Equal("Development", original.Name.Value);
        Assert.Equal("Project Scena", renamed.Name.Value);
        Assert.Equal(original.Id, renamed.Id);
    }

    [Theory]
    [InlineData(ProgramOrigin.Observed)]
    [InlineData(ProgramOrigin.Installed)]
    public void AnyDiscoveredProgramCanBecomeAWorkspaceRole(ProgramOrigin origin)
    {
        ProgramReference program = CreateProgram(origin);
        PlacementPreference placement = new(
            new MonitorTarget("display-2"),
            new LayoutSlotId("right-pane"),
            2);
        WorkspaceRole role = WorkspaceRole.Create(new WorkspaceRoleName("Reference"), program, placement);

        Workspace workspace = Workspace.Create(new WorkspaceName("Development")).AddRole(role);

        WorkspaceRole savedRole = Assert.Single(workspace.Roles);
        Assert.Equal(origin, savedRole.Program.Origin);
        Assert.Equal("display-2", savedRole.Placement.Monitor.Value);
        Assert.Equal("right-pane", savedRole.Placement.Slot.Value);
        Assert.Equal(2, savedRole.Placement.Order);
    }

    [Fact]
    public void AnyRoleCanBecomeATemporaryInterventionWithAChosenShortcut()
    {
        KeyboardShortcut shortcut = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, "o");
        WorkspaceRole role = CreateRole("Notes", 0).AsIntervention(shortcut);

        Workspace workspace = Workspace.Create(new WorkspaceName("Development")).AddRole(role);

        WorkspaceRole intervention = Assert.Single(workspace.Roles);
        Assert.True(intervention.IsIntervention);
        Assert.Equal("Ctrl+Alt+O", intervention.Intervention!.Shortcut.ToString());
    }

    [Fact]
    public void WorkspaceRejectsConflictingInterventionShortcuts()
    {
        KeyboardShortcut shortcut = new(ShortcutModifiers.Alt, "T");
        Workspace workspace = Workspace.Create(new WorkspaceName("Development"))
            .AddRole(CreateRole("Chat", 0).AsIntervention(shortcut));

        Assert.Throws<ArgumentException>(() =>
            workspace.AddRole(CreateRole("Notes", 1).AsIntervention(shortcut)));
    }

    [Fact]
    public void WorkspaceShortcutSurvivesAggregateChangesAndCannotConflictWithAnIntervention()
    {
        KeyboardShortcut workspaceShortcut = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, "D");
        Workspace workspace = Workspace.Create(new WorkspaceName("Development"))
            .WithShortcut(workspaceShortcut)
            .Rename(new WorkspaceName("Development Scena"));

        Assert.Equal("Ctrl+Alt+D", workspace.Shortcut!.ToString());
        Assert.Throws<ArgumentException>(() =>
            workspace.AddRole(CreateRole("Discord", 0).AsIntervention(workspaceShortcut)));
    }

    [Fact]
    public void WorkspaceRoleCanBeMovedAndChangedBackToPersistent()
    {
        WorkspaceRole intervention = CreateRole("Files", 0)
            .AsIntervention(new KeyboardShortcut(ShortcutModifiers.Windows, "E"));
        PlacementPreference destination = new(
            MonitorTarget.Primary,
            new LayoutSlotId("left"),
            3);

        WorkspaceRole updated = intervention.MoveTo(destination).AsPersistent();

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

    private static WorkspaceRole CreateRole(string name, int order) =>
        WorkspaceRole.Create(
            new WorkspaceRoleName(name),
            CreateProgram(ProgramOrigin.Installed),
            new PlacementPreference(MonitorTarget.Primary, new LayoutSlotId("main"), order));

    private static ProgramReference CreateProgram(ProgramOrigin origin) =>
        new(
            new ProgramId($"{origin}-program"),
            "Test program",
            @"C:\Programs\test.exe",
            origin);
}
