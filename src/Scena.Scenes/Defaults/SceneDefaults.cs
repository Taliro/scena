using Scena.Scenes.Model;

namespace Scena.Scenes.Defaults;

public static class SceneDefaults
{
    public static readonly SceneId DevelopmentId = new(new Guid("2f826c9a-2dc7-44ce-a785-2638ac1e63b3"));
    public static readonly SceneId CommunicationId = new(new Guid("a15946b9-7a6b-4bd0-82cc-81c751f8cf6b"));
    public static readonly SceneId PersonalId = new(new Guid("645b3083-49ed-437e-adc4-9cfdd6543c97"));

    public static IReadOnlyList<Scene> Create() =>
    [
        new Scene(
            DevelopmentId,
            "Développement",
            [
                new SceneRole(new RoleId("ide"), "IntelliJ", RoleKind.Ide),
                new SceneRole(new RoleId("browser"), "Navigateur", RoleKind.Browser),
                new SceneRole(new RoleId("notes"), "Obsidian", RoleKind.Notes),
                new SceneRole(new RoleId("teams"), "Teams", RoleKind.Communication, isIntervention: true),
                new SceneRole(new RoleId("terminal"), "Terminal", RoleKind.Terminal),
            ]),
        new Scene(
            CommunicationId,
            "Communication",
            [
                new SceneRole(new RoleId("teams"), "Teams", RoleKind.Communication),
                new SceneRole(new RoleId("notes"), "Obsidian", RoleKind.Notes),
                new SceneRole(new RoleId("browser"), "Navigateur", RoleKind.Browser),
            ]),
        new Scene(
            PersonalId,
            "Personnel",
            [
                new SceneRole(new RoleId("browser"), "Navigateur", RoleKind.Browser),
                new SceneRole(new RoleId("files"), "Explorer", RoleKind.Files, isIntervention: true),
            ]),
    ];
}

