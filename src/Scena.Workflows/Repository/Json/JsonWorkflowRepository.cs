using System.Text.Json;
using Scena.Workflows.Identity;
using Scena.Workflows.Model;
using Scena.Workflows.Repository.Errors;
using Scena.Workflows.Repository.Paths;
using Scena.Workflows.Repository.Serialization;
using Scena.Workflows.Repository.Storage;

namespace Scena.Workflows.Repository.Json;

public sealed class JsonWorkflowRepository : IWorkflowRepository, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly IWorkflowDocumentSerializer _serializer;
    private readonly IWorkflowDocumentStore _store;

    public JsonWorkflowRepository(string filePath)
        : this(new FixedWorkflowStoragePath(filePath))
    {
    }

    public JsonWorkflowRepository(IWorkflowStoragePath storagePath)
        : this(
            new AtomicFileWorkflowDocumentStore(storagePath),
            new JsonWorkflowDocumentSerializer())
    {
    }

    internal JsonWorkflowRepository(
        IWorkflowDocumentStore store,
        IWorkflowDocumentSerializer serializer)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
    }

    public async ValueTask<IReadOnlyList<Workflow>> ListAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<Workflow> workflows = await LoadAsync(cancellationToken).ConfigureAwait(false);
            return OrderWorkflows(workflows);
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

    public async ValueTask<Workflow?> FindAsync(
        WorkflowId id,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            IReadOnlyList<Workflow> workflows = await LoadAsync(cancellationToken).ConfigureAwait(false);
            return workflows.FirstOrDefault(workflow => workflow.Id == id);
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

    public async ValueTask SaveAsync(Workflow workflow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Dictionary<WorkflowId, Workflow> workflows = await LoadIndexAsync(cancellationToken).ConfigureAwait(false);
            workflows[workflow.Id] = workflow;
            await PersistAsync(workflows.Values, cancellationToken).ConfigureAwait(false);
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

    public async ValueTask<bool> DeleteAsync(WorkflowId id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Dictionary<WorkflowId, Workflow> workflows = await LoadIndexAsync(cancellationToken).ConfigureAwait(false);
            if (!workflows.Remove(id))
            {
                return false;
            }

            await PersistAsync(workflows.Values, cancellationToken).ConfigureAwait(false);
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

    private static Workflow[] OrderWorkflows(IEnumerable<Workflow> workflows) =>
        workflows
            .OrderBy(workflow => workflow.Name.Value, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(workflow => workflow.Id.Value)
            .ToArray();

    private static bool IsPersistenceFailure(Exception exception) =>
        exception is JsonException
            or IOException
            or UnauthorizedAccessException
            or ArgumentException
            or InvalidOperationException
            or NotSupportedException;

    private async ValueTask<IReadOnlyList<Workflow>> LoadAsync(CancellationToken cancellationToken)
    {
        string? content = await _store.ReadAsync(cancellationToken).ConfigureAwait(false);
        return content is null
            ? Array.Empty<Workflow>()
            : WorkflowDocumentMapper.ToWorkflows(_serializer.Deserialize(content));
    }

    private async ValueTask<Dictionary<WorkflowId, Workflow>> LoadIndexAsync(
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Workflow> workflows = await LoadAsync(cancellationToken).ConfigureAwait(false);
        Dictionary<WorkflowId, Workflow> index = [];
        foreach (Workflow workflow in workflows)
        {
            if (!index.TryAdd(workflow.Id, workflow))
            {
                throw new InvalidDataException($"The workflow '{workflow.Id}' occurs more than once.");
            }
        }

        return index;
    }

    private ValueTask PersistAsync(IEnumerable<Workflow> workflows, CancellationToken cancellationToken)
    {
        string content = _serializer.Serialize(WorkflowDocumentMapper.ToDocument(OrderWorkflows(workflows)));
        return _store.WriteAsync(content, cancellationToken);
    }

    private WorkflowPersistenceException CreatePersistenceException(Exception exception) =>
        new(_store.FilePath, exception);
}
