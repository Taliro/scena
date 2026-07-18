using Scena.Layouts.Model;
using Scena.Scenes.Model;

namespace Scena.Layouts.Catalog;

public sealed class InMemorySceneLayoutCatalog : ISceneLayoutCatalog
{
    private readonly Dictionary<SceneId, SceneLayout> _layouts;

    public InMemorySceneLayoutCatalog(IEnumerable<SceneLayout> layouts)
    {
        ArgumentNullException.ThrowIfNull(layouts);
        _layouts = layouts.ToDictionary(layout => layout.SceneId);
    }

    public ValueTask<SceneLayout?> FindAsync(SceneId sceneId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _layouts.TryGetValue(sceneId, out SceneLayout? layout);
        return ValueTask.FromResult(layout);
    }
}
