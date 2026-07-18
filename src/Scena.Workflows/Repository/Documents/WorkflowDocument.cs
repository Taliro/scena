namespace Scena.Workflows.Repository.Documents;

internal sealed record WorkflowDocument(
    int SchemaVersion,
    IReadOnlyList<WorkflowDocumentItem> Workflows)
{
    public const int CurrentSchemaVersion = 1;
}
