using Scena.Workspaces.Repository.Documents.Details;

namespace Scena.Workspaces.Repository.Documents;

internal sealed record WorkspaceDocumentItem(
    Guid Id,
    string Name,
    IReadOnlyList<WorkspaceRoleDocument> Roles,
    ShortcutDocument? Shortcut = null);
