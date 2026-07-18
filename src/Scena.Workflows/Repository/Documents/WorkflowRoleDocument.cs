using Scena.Workflows.Repository.Documents.Details;

namespace Scena.Workflows.Repository.Documents;

internal sealed record WorkflowRoleDocument(
    Guid Id,
    string Name,
    ProgramDocument Program,
    PlacementDocument Placement,
    InterventionDocument? Intervention);
