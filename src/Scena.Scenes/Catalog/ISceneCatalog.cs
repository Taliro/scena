using Scena.Scenes.Model;

namespace Scena.Scenes.Catalog;

public interface ISceneCatalog
{
    ValueTask<IReadOnlyList<Scene>> ListAsync(CancellationToken cancellationToken = default);

    ValueTask<Scene?> FindAsync(SceneId id, CancellationToken cancellationToken = default);
}

