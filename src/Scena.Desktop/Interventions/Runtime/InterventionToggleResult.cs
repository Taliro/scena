using Scena.Workflows.Identity;

namespace Scena.Desktop.Interventions.Runtime;

public sealed record InterventionToggleResult(
    WorkflowRoleId RoleId,
    InterventionToggleOutcome Outcome,
    string? Handle);
