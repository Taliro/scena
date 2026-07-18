using Scena.Workflows.Repository.Documents.Details;

namespace Scena.Workflows.Repository.Documents;

internal sealed record WorkflowDocumentItem(
    Guid Id,
    string Name,
    IReadOnlyList<WorkflowRoleDocument> Roles,
    ShortcutDocument? Shortcut = null);
