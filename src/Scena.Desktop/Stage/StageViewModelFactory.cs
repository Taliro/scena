using Scena.Layouts.Model;
using Scena.Scenes.Model;
using Scena.Desktop.Stage.Presentation;

namespace Scena.Desktop.Stage;

public sealed class StageViewModelFactory(IRolePresentationStrategy presentationStrategy) : IStageViewModelFactory
{
    private static readonly NormalizedBounds FullMonitor = new(0, 0, 1, 1);

    public IReadOnlyList<MonitorStageViewModel> Create(Scene scene, SceneLayout? layout)
    {
        IReadOnlyList<WindowPlacement> placements = layout?.Placements
            ?? scene.Roles.Select(role => new WindowPlacement(role.Id, MonitorSlot.Primary, FullMonitor)).ToArray();

        Dictionary<RoleId, SceneRole> roles = scene.Roles.ToDictionary(role => role.Id);

        return placements
            .Where(placement => roles.ContainsKey(placement.RoleId))
            .GroupBy(placement => placement.Monitor)
            .OrderBy(group => group.Key)
            .Select(group => new MonitorStageViewModel(
                group.Key,
                GetMonitorName(group.Key),
                group.OrderBy(placement => placement.ZOrder)
                    .Select(placement => CreateTile(roles[placement.RoleId], placement.Bounds))
                    .ToArray()))
            .ToArray();
    }

    private WindowTileViewModel CreateTile(SceneRole role, NormalizedBounds bounds)
    {
        RolePresentation presentation = presentationStrategy.Describe(role);
        return new WindowTileViewModel(role.DisplayName, presentation.Caption, presentation.Glyph, role.IsIntervention, bounds);
    }

    private static string GetMonitorName(MonitorSlot slot) => slot switch
    {
        MonitorSlot.Primary => "Écran principal",
        MonitorSlot.Secondary => "Écran secondaire",
        MonitorSlot.Tertiary => "Troisième écran",
        _ => slot.ToString(),
    };
}
