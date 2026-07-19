using Scena.Workspaces.Identity;

namespace Scena.Desktop.Interventions.Runtime.State;

internal sealed record InterventionFrame(
    WorkspaceRoleId RoleId,
    string Handle,
    string? PreviousHandle);
