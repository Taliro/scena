using Scena.Layouts.Model;
using Scena.Scenes.Model;

namespace Scena.Layouts.Catalog;

public interface ISceneLayoutCatalog
{
    ValueTask<SceneLayout?> FindAsync(SceneId sceneId, CancellationToken cancellationToken = default);
}

