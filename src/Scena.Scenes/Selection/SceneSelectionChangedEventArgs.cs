using Scena.Scenes.Model;

namespace Scena.Scenes.Selection;

public sealed class SceneSelectionChangedEventArgs(Scene? previous, Scene current) : EventArgs
{
    public Scene? Previous { get; } = previous;

    public Scene Current { get; } = current;
}

