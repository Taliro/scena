namespace Scena.Workflows.Repository.Storage;

internal interface IWorkflowDocumentStore
{
    string FilePath { get; }

    ValueTask<string?> ReadAsync(CancellationToken cancellationToken);

    ValueTask WriteAsync(string content, CancellationToken cancellationToken);
}
