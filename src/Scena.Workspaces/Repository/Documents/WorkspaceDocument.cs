namespace Scena.Workspaces.Repository.Documents;

internal sealed record WorkspaceDocument(
    int SchemaVersion,
    IReadOnlyList<WorkspaceDocumentItem> Workspaces)
{
    public const int CurrentSchemaVersion = 1;
}
