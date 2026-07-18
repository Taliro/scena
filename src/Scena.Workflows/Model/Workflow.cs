using Scena.Workflows.Identity;
using Scena.Workflows.Interventions;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;

namespace Scena.Workflows.Model;

public sealed class Workflow
{
    private readonly IReadOnlyList<WorkflowRole> _roles;

    public Workflow(
        WorkflowId id,
        WorkflowName name,
        IEnumerable<WorkflowRole> roles,
        KeyboardShortcut? shortcut = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(roles);

        WorkflowRole[] materializedRoles = roles.ToArray();
        EnsureRoleIdentifiersAreUnique(materializedRoles);
        EnsureInterventionShortcutsAreUnique(materializedRoles);
        EnsureWorkspaceShortcutIsUnique(shortcut, materializedRoles);
        EnsurePlacementsAreUnique(materializedRoles);

        Id = id;
        Name = name;
        Shortcut = shortcut;
        _roles = Array.AsReadOnly(materializedRoles);
    }

    public WorkflowId Id { get; }

    public WorkflowName Name { get; }

    public KeyboardShortcut? Shortcut { get; }

    public IReadOnlyList<WorkflowRole> Roles => _roles;

    public static Workflow Create(WorkflowName name) => new(WorkflowId.New(), name, []);

    public Workflow Rename(WorkflowName name) =>
        new(Id, name ?? throw new ArgumentNullException(nameof(name)), _roles, Shortcut);

    public Workflow WithShortcut(KeyboardShortcut? shortcut) => new(Id, Name, _roles, shortcut);

    public Workflow AddRole(WorkflowRole role)
    {
        ArgumentNullException.ThrowIfNull(role);
        return new Workflow(Id, Name, [.. _roles, role], Shortcut);
    }

    public Workflow ReplaceRole(WorkflowRole role)
    {
        ArgumentNullException.ThrowIfNull(role);
        if (!_roles.Any(candidate => candidate.Id == role.Id))
        {
            throw new KeyNotFoundException($"The workflow role '{role.Id}' does not exist.");
        }

        return new Workflow(
            Id,
            Name,
            _roles.Select(candidate => candidate.Id == role.Id ? role : candidate),
            Shortcut);
    }

    public Workflow RemoveRole(WorkflowRoleId roleId)
    {
        if (!_roles.Any(candidate => candidate.Id == roleId))
        {
            throw new KeyNotFoundException($"The workflow role '{roleId}' does not exist.");
        }

        return new Workflow(Id, Name, _roles.Where(candidate => candidate.Id != roleId), Shortcut);
    }

    private static void EnsureRoleIdentifiersAreUnique(IEnumerable<WorkflowRole> roles)
    {
        HashSet<WorkflowRoleId> identifiers = [];
        foreach (WorkflowRole role in roles)
        {
            if (!identifiers.Add(role.Id))
            {
                throw new ArgumentException($"The workflow role '{role.Id}' occurs more than once.", nameof(roles));
            }
        }
    }

    private static void EnsureInterventionShortcutsAreUnique(IEnumerable<WorkflowRole> roles)
    {
        HashSet<KeyboardShortcut> shortcuts = [];
        foreach (WorkflowRole role in roles.Where(role => role.Intervention is not null))
        {
            if (!shortcuts.Add(role.Intervention!.Shortcut))
            {
                throw new ArgumentException(
                    $"The intervention shortcut '{role.Intervention.Shortcut}' occurs more than once.",
                    nameof(roles));
            }
        }
    }

    private static void EnsureWorkspaceShortcutIsUnique(
        KeyboardShortcut? shortcut,
        IEnumerable<WorkflowRole> roles)
    {
        if (shortcut is not null && roles.Any(role => role.Intervention?.Shortcut == shortcut))
        {
            throw new ArgumentException(
                $"The workspace shortcut '{shortcut}' is already used by an intervention.",
                nameof(shortcut));
        }
    }

    private static void EnsurePlacementsAreUnique(IEnumerable<WorkflowRole> roles)
    {
        HashSet<(MonitorTarget Monitor, LayoutSlotId Slot, int Order)> placements = [];
        foreach (WorkflowRole role in roles)
        {
            PlacementPreference placement = role.Placement;
            if (!placements.Add((placement.Monitor, placement.Slot, placement.Order)))
            {
                throw new ArgumentException(
                    $"The placement '{placement.Monitor}/{placement.Slot}/{placement.Order}' occurs more than once.",
                    nameof(roles));
            }
        }
    }
}
