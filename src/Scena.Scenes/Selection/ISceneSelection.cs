using Scena.Scenes.Model;

namespace Scena.Scenes.Selection;

public interface ISceneSelection
{
    event EventHandler<SceneSelectionChangedEventArgs>? Changed;

    Scene? Current { get; }

    ValueTask SelectAsync(SceneId id, CancellationToken cancellationToken = default);
}

