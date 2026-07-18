using Scena.Scenes.Model;

namespace Scena.Desktop.Stage.Presentation;

public sealed class RolePresentationStrategy : IRolePresentationStrategy
{
    public RolePresentation Describe(SceneRole role) => role.Kind switch
    {
        RoleKind.Ide => new RolePresentation("\uE943", "Éditeur"),
        RoleKind.Browser => new RolePresentation("\uE774", "Référence"),
        RoleKind.Communication => new RolePresentation("\uE8BD", role.IsIntervention ? "Intervention prête" : "Communication"),
        RoleKind.Notes => new RolePresentation("\uE70B", "Notes"),
        RoleKind.Terminal => new RolePresentation("\uE756", "Coulisses"),
        RoleKind.Files => new RolePresentation("\uE8B7", role.IsIntervention ? "Intervention prête" : "Fichiers"),
        _ => new RolePresentation("\uE713", "Utilitaire"),
    };
}

