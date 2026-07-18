using Scena.Layouts.Model;
using Scena.Scenes.Model;

namespace Scena.Desktop.Stage;

public interface IStageViewModelFactory
{
    IReadOnlyList<MonitorStageViewModel> Create(Scene scene, SceneLayout? layout);
}
