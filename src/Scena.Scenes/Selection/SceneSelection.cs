using Scena.Scenes.Catalog;
using Scena.Scenes.Model;

namespace Scena.Scenes.Selection;

public sealed class SceneSelection(ISceneCatalog catalog) : ISceneSelection, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public event EventHandler<SceneSelectionChangedEventArgs>? Changed;

    public Scene? Current { get; private set; }

    public async ValueTask SelectAsync(SceneId id, CancellationToken cancellationToken = default)
    {
        SceneSelectionChangedEventArgs? change = null;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Scene next = await catalog.FindAsync(id, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Scene '{id}' does not exist.");

            if (Current?.Id == next.Id)
            {
                return;
            }

            Scene? previous = Current;
            Current = next;
            change = new SceneSelectionChangedEventArgs(previous, next);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke(this, change);
    }

    public void Dispose()
    {
        _gate.Dispose();
    }
}
