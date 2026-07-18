using Scena.Scenes.Model;

namespace Scena.Scenes.Catalog;

public sealed class InMemorySceneCatalog : ISceneCatalog
{
    private readonly IReadOnlyList<Scene> _scenes;

    public InMemorySceneCatalog(IEnumerable<Scene> scenes)
    {
        ArgumentNullException.ThrowIfNull(scenes);

        Scene[] materializedScenes = scenes.ToArray();
        if (materializedScenes.Select(scene => scene.Id).Distinct().Count() != materializedScenes.Length)
        {
            throw new ArgumentException("Scene identifiers must be unique.", nameof(scenes));
        }

        _scenes = materializedScenes;
    }

    public ValueTask<IReadOnlyList<Scene>> ListAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(_scenes);
    }

    public ValueTask<Scene?> FindAsync(SceneId id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(_scenes.FirstOrDefault(scene => scene.Id == id));
    }
}

