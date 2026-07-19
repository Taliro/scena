using System.Text.Json;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Model;
using Scena.Workspaces.Repository.Errors;
using Scena.Workspaces.Repository.Paths;
using Scena.Workspaces.Repository.Serialization;
using Scena.Workspaces.Repository.Storage;

namespace Scena.Workspaces.Repository.Json;

public sealed class JsonWorkspaceRepository : IWorkspaceRepository, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly IWorkspaceDocumentSerializer _serializer;
    private readonly IWorkspaceDocumentStore _store;

    public JsonWorkspaceRepository(string filePath)
        : this(new FixedWorkspaceStoragePath(filePath))
    {
    }

    public JsonWorkspaceRepository(IWorkspaceStoragePath storagePath)
        : this(
            new AtomicFileWorkspaceDocumentStore(storagePath),
            new JsonWorkspaceDocumentSerializer())
    {
    }

    internal JsonWorkspaceRepository(
        IWorkspaceDocumentStore store,
        IWorkspaceDocumentSerializer serializer)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
    }

    public async ValueTask<IReadOnlyList<Workspace>> ListAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<Workspace> workspaces = await LoadAsync(cancellationToken).ConfigureAwait(false);
            return OrderWorkspaces(workspaces);
        }
        catch (Exception exception) when (IsPersistenceFailure(exception))
        {
            throw CreatePersistenceException(exception);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<Workspace?> FindAsync(
        WorkspaceId id,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<Workspace> workspaces = await LoadAsync(cancellationToken).ConfigureAwait(false);
            return workspaces.FirstOrDefault(workspace => workspace.Id == id);
        }
        catch (Exception exception) when (IsPersistenceFailure(exception))
        {
            throw CreatePersistenceException(exception);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask SaveAsync(Workspace workspace, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Dictionary<WorkspaceId, Workspace> workspaces = await LoadIndexAsync(cancellationToken).ConfigureAwait(false);
            workspaces[workspace.Id] = workspace;
            await PersistAsync(workspaces.Values, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsPersistenceFailure(exception))
        {
            throw CreatePersistenceException(exception);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<bool> DeleteAsync(WorkspaceId id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Dictionary<WorkspaceId, Workspace> workspaces = await LoadIndexAsync(cancellationToken).ConfigureAwait(false);
            if (!workspaces.Remove(id))
            {
                return false;
            }

            await PersistAsync(workspaces.Values, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (IsPersistenceFailure(exception))
        {
            throw CreatePersistenceException(exception);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _gate.Dispose();
        GC.SuppressFinalize(this);
    }

    private static Workspace[] OrderWorkspaces(IEnumerable<Workspace> workspaces) =>
        workspaces
            .OrderBy(workspace => workspace.Name.Value, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(workspace => workspace.Id.Value)
            .ToArray();

    private static bool IsPersistenceFailure(Exception exception) =>
        exception is JsonException
            or IOException
            or UnauthorizedAccessException
            or ArgumentException
            or InvalidOperationException
            or NotSupportedException;

    private async ValueTask<IReadOnlyList<Workspace>> LoadAsync(CancellationToken cancellationToken)
    {
        string? content = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
        return content is null
            ? Array.Empty<Workspace>()
            : WorkspaceDocumentMapper.ToWorkspaces(_serializer.Deserialize(content));
    }

    private async ValueTask<Dictionary<WorkspaceId, Workspace>> LoadIndexAsync(
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Workspace> workspaces = await LoadAsync(cancellationToken).ConfigureAwait(false);
        Dictionary<WorkspaceId, Workspace> index = [];
        foreach (Workspace workspace in workspaces)
        {
            if (!index.TryAdd(workspace.Id, workspace))
            {
                throw new InvalidDataException($"The workspace '{workspace.Id}' occurs more than once.");
            }
        }

        return index;
    }

    private ValueTask PersistAsync(IEnumerable<Workspace> workspaces, CancellationToken cancellationToken)
    {
        string content = _serializer.Serialize(WorkspaceDocumentMapper.ToDocument(OrderWorkspaces(workspaces)));
        return _store.WriteAsync(content, cancellationToken);
    }

    private WorkspacePersistenceException CreatePersistenceException(Exception exception) =>
        new(_store.FilePath, exception);
}
