using Scena.Layouts.Model;
using Scena.Scenes.Model;

namespace Scena.Desktop.Stage.Backstage;

public sealed class BackstageViewModelFactory(IStageViewModelFactory stageFactory) : IBackstageViewModelFactory
{
    public IReadOnlyList<WindowTileViewModel> Create(Scene scene, SceneLayout? layout)
    {
        HashSet<RoleId> placedRoles = layout?.Placements
            .Select(placement => placement.RoleId)
            .ToHashSet() ?? [];
        Scene backstage = new(
            scene.Id,
            scene.Name,
            scene.Roles.Where(role => !placedRoles.Contains(role.Id)));

        return stageFactory.Create(backstage, null)
            .SelectMany(monitor => monitor.Windows)
            .ToArray();
    }
}
