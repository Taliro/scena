using Scena.Workspaces.Identity;

namespace Scena.Desktop.Interventions.Runtime;

public sealed record InterventionToggleResult(
    WorkspaceRoleId RoleId,
    InterventionToggleOutcome Outcome,
    string? Handle);
