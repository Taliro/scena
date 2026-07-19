using Scena.Workspaces.Repository.Documents.Details;

namespace Scena.Workspaces.Repository.Documents;

internal sealed record WorkspaceRoleDocument(
    Guid Id,
    string Name,
    ProgramDocument Program,
    PlacementDocument Placement,
    InterventionDocument? Intervention);
