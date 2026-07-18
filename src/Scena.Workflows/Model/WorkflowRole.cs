using Scena.Workflows.Identity;
using Scena.Workflows.Interventions;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;
using Scena.Workflows.Programs;

namespace Scena.Workflows.Model;

public sealed record WorkflowRole
{
    public WorkflowRole(
        WorkflowRoleId id,
        WorkflowRoleName name,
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

    public WorkflowRoleId Id { get; }

    public WorkflowRoleName Name { get; }

    public ProgramReference Program { get; }

    public PlacementPreference Placement { get; }

    public InterventionSettings? Intervention { get; }

    public bool IsIntervention => Intervention is not null;

    public static WorkflowRole Create(
        WorkflowRoleName name,
        ProgramReference program,
        PlacementPreference placement) =>
        new(WorkflowRoleId.New(), name, program, placement);

    public WorkflowRole Rename(WorkflowRoleName name) =>
        new(
            Id,
            name ?? throw new ArgumentNullException(nameof(name)),
            Program,
            Placement,
            Intervention);

    public WorkflowRole MoveTo(PlacementPreference placement) =>
        new(
            Id,
            Name,
            Program,
            placement ?? throw new ArgumentNullException(nameof(placement)),
            Intervention);

    public WorkflowRole AsIntervention(KeyboardShortcut shortcut) =>
        new(Id, Name, Program, Placement, new InterventionSettings(shortcut));

    public WorkflowRole AsPersistent() => new(Id, Name, Program, Placement);
}
