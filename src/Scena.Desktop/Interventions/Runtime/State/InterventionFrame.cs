using Scena.Workflows.Identity;

namespace Scena.Desktop.Interventions.Runtime.State;

internal sealed record InterventionFrame(
    WorkflowRoleId RoleId,
    string Handle,
    string? PreviousHandle);
