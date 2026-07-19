using Scena.Workspaces.Identity;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;

namespace Scena.Workspaces.Model;

public sealed class Workspace
{
    private readonly IReadOnlyList<WorkspaceRole> _roles;

    public Workspace(
        WorkspaceId id,
        WorkspaceName name,
        IEnumerable<WorkspaceRole> roles,
        KeyboardShortcut? shortcut = null)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(roles);

        WorkspaceRole[] materializedRoles = roles.ToArray();
        EnsureRoleIdentifiersAreUnique(materializedRoles);
        EnsureInterventionShortcutsAreUnique(materializedRoles);
        EnsureWorkspaceShortcutIsUnique(shortcut, materializedRoles);
        EnsurePlacementsAreUnique(materializedRoles);

        Id = id;
        Name = name;
        Shortcut = shortcut;
        _roles = Array.AsReadOnly(materializedRoles);
    }

    public WorkspaceId Id { get; }

    public WorkspaceName Name { get; }

    public KeyboardShortcut? Shortcut { get; }

    public IReadOnlyList<WorkspaceRole> Roles => _roles;

    public static Workspace Create(WorkspaceName name) => new(WorkspaceId.New(), name, []);

    public Workspace Rename(WorkspaceName name) =>
        new(Id, name ?? throw new ArgumentNullException(nameof(name)), _roles, Shortcut);

    public Workspace WithShortcut(KeyboardShortcut? shortcut) => new(Id, Name, _roles, shortcut);

    public Workspace AddRole(WorkspaceRole role)
    {
        ArgumentNullException.ThrowIfNull(role);
        return new Workspace(Id, Name, [.. _roles, role], Shortcut);
    }

    public Workspace ReplaceRole(WorkspaceRole role)
    {
        ArgumentNullException.ThrowIfNull(role);
        if (!_roles.Any(candidate => candidate.Id == role.Id))
        {
            throw new KeyNotFoundException($"The workspace role '{role.Id}' does not exist.");
        }

        return new Workspace(
            Id,
            Name,
            _roles.Select(candidate => candidate.Id == role.Id ? role : candidate),
            Shortcut);
    }

    public Workspace RemoveRole(WorkspaceRoleId roleId)
    {
        if (!_roles.Any(candidate => candidate.Id == roleId))
        {
            throw new KeyNotFoundException($"The workspace role '{roleId}' does not exist.");
        }

        return new Workspace(Id, Name, _roles.Where(candidate => candidate.Id != roleId), Shortcut);
    }

    private static void EnsureRoleIdentifiersAreUnique(IEnumerable<WorkspaceRole> roles)
    {
        HashSet<WorkspaceRoleId> identifiers = [];
        foreach (WorkspaceRole role in roles)
        {
            if (!identifiers.Add(role.Id))
            {
                throw new ArgumentException($"The workspace role '{role.Id}' occurs more than once.", nameof(roles));
            }
        }
    }

    private static void EnsureInterventionShortcutsAreUnique(IEnumerable<WorkspaceRole> roles)
    {
        HashSet<KeyboardShortcut> shortcuts = [];
        foreach (WorkspaceRole role in roles.Where(role => role.Intervention is not null))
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
        IEnumerable<WorkspaceRole> roles)
    {
        if (shortcut is not null && roles.Any(role => role.Intervention?.Shortcut == shortcut))
        {
            throw new ArgumentException(
                $"The workspace shortcut '{shortcut}' is already used by an intervention.",
                nameof(shortcut));
        }
    }

    private static void EnsurePlacementsAreUnique(IEnumerable<WorkspaceRole> roles)
    {
        HashSet<(MonitorTarget Monitor, LayoutSlotId Slot, int Order)> placements = [];
        foreach (WorkspaceRole role in roles)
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
