using Scena.Layouts.Model;
using Scena.Scenes.Defaults;
using Scena.Scenes.Model;

namespace Scena.Layouts.Defaults;

public static class SceneLayoutDefaults
{
    public static IReadOnlyList<SceneLayout> Create() =>
    [
        new SceneLayout(
            SceneDefaults.DevelopmentId,
            [
                new WindowPlacement(new RoleId("ide"), MonitorSlot.Primary, new NormalizedBounds(0, 0, 1, 1)),
                new WindowPlacement(new RoleId("browser"), MonitorSlot.Secondary, new NormalizedBounds(0, 0, 0.5, 0.5)),
                new WindowPlacement(new RoleId("notes"), MonitorSlot.Secondary, new NormalizedBounds(0.5, 0, 0.5, 0.5)),
                new WindowPlacement(new RoleId("teams"), MonitorSlot.Secondary, new NormalizedBounds(0, 0.5, 1, 0.5)),
            ]),
        new SceneLayout(
            SceneDefaults.CommunicationId,
            [
                new WindowPlacement(new RoleId("teams"), MonitorSlot.Primary, new NormalizedBounds(0, 0, 0.65, 1)),
                new WindowPlacement(new RoleId("notes"), MonitorSlot.Primary, new NormalizedBounds(0.65, 0, 0.35, 0.5)),
                new WindowPlacement(new RoleId("browser"), MonitorSlot.Primary, new NormalizedBounds(0.65, 0.5, 0.35, 0.5)),
            ]),
        new SceneLayout(
            SceneDefaults.PersonalId,
            [
                new WindowPlacement(new RoleId("browser"), MonitorSlot.Primary, new NormalizedBounds(0, 0, 1, 1)),
            ]),
    ];
}

