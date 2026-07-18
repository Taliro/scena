using Scena.Layouts.Model;
using Scena.Scenes.Model;

namespace Scena.Desktop.Stage.Backstage;

public interface IBackstageViewModelFactory
{
    IReadOnlyList<WindowTileViewModel> Create(Scene scene, SceneLayout? layout);
}
