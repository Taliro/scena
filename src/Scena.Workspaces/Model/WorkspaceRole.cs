using Scena.Workspaces.Identity;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;

namespace Scena.Workspaces.Model;

public sealed record WorkspaceRole
{
    public WorkspaceRole(
        WorkspaceRoleId id,
        WorkspaceRoleName name,
        ProgramReference program,
        PlacementPreference placement,
        InterventionSettings? intervention = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(placement);

        Id = id;
        Name = name;
        Program = program;
        Placement = placement;
        Intervention = intervention;
    }

    public WorkspaceRoleId Id { get; }

    public WorkspaceRoleName Name { get; }

    public ProgramReference Program { get; }

    public PlacementPreference Placement { get; }

    public InterventionSettings? Intervention { get; }

    public bool IsIntervention => Intervention is not null;

    public static WorkspaceRole Create(
        WorkspaceRoleName name,
        ProgramReference program,
        PlacementPreference placement) =>
        new(WorkspaceRoleId.New(), name, program, placement);

    public WorkspaceRole Rename(WorkspaceRoleName name) =>
        new(
            Id,
            name ?? throw new ArgumentNullException(nameof(name)),
            Program,
            Placement,
            Intervention);

    public WorkspaceRole MoveTo(PlacementPreference placement) =>
        new(
            Id,
            Name,
            Program,
            placement ?? throw new ArgumentNullException(nameof(placement)),
            Intervention);

    public WorkspaceRole AsIntervention(KeyboardShortcut shortcut) =>
        new(Id, Name, Program, Placement, new InterventionSettings(shortcut));

    public WorkspaceRole AsPersistent() => new(Id, Name, Program, Placement);
}
