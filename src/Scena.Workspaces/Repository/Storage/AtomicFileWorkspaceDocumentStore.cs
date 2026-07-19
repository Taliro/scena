using System.Text;
using Scena.Workspaces.Repository.Paths;

namespace Scena.Workspaces.Repository.Storage;

internal sealed class AtomicFileWorkspaceDocumentStore : IWorkspaceDocumentStore
{
    private static readonly Encoding DocumentEncoding = new UTF8Encoding(false);
    private readonly IWorkspaceStoragePath _storagePath;

    public AtomicFileWorkspaceDocumentStore(IWorkspaceStoragePath storagePath)
    {
        _storagePath = storagePath ?? throw new ArgumentNullException(nameof(storagePath));
    }

    public string FilePath
    {
        get
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(_storagePath.FilePath);
            return Path.GetFullPath(_storagePath.FilePath);
        }
    }

    public async ValueTask<string?> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string filePath = FilePath;
        return File.Exists(filePath)
            ? await File.ReadAllTextAsync(filePath, DocumentEncoding, cancellationToken).ConfigureAwait(false)
            : null;
    }

    public async ValueTask WriteAsync(string content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        cancellationToken.ThrowIfCancellationRequested();

        string filePath = FilePath;
        string directory = Path.GetDirectoryName(filePath)
            ?? throw new InvalidOperationException("A workspace storage directory is required.");
        Directory.CreateDirectory(directory);

        string temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(filePath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await WriteTemporaryDocumentAsync(temporaryPath, content, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            if (File.Exists(filePath))
            {
                File.Replace(temporaryPath, filePath, destinationBackupFileName: null, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryPath, filePath);
            }
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static async ValueTask WriteTemporaryDocumentAsync(
        string temporaryPath,
        string content,
        CancellationToken cancellationToken)
    {
        await using FileStream stream = new(
            temporaryPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 4096,
            FileOptions.Asynchronous | FileOptions.WriteThrough);
        await using StreamWriter writer = new(stream, DocumentEncoding, bufferSize: 4096, leaveOpen: true);

        await writer.WriteAsync(content.AsMemory(), cancellationToken).ConfigureAwait(false);
        await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}
