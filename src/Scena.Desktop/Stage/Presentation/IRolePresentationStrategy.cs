using Scena.Scenes.Model;

namespace Scena.Desktop.Stage.Presentation;

public interface IRolePresentationStrategy
{
    RolePresentation Describe(SceneRole role);
}

