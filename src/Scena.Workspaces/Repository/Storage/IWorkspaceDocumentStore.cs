namespace Scena.Workspaces.Repository.Storage;

internal interface IWorkspaceDocumentStore
{
    string FilePath { get; }

    ValueTask<string?> ReadAsync(CancellationToken cancellationToken);

    ValueTask WriteAsync(string content, CancellationToken cancellationToken);
}
