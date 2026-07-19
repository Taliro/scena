using System.Globalization;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Tests.Localization;

internal sealed class TestTextLocalizer : ITextLocalizer
{
    private static readonly Dictionary<string, string> Texts = new()
    {
        ["ApplicationFallback"] = "Application",
        ["ApplicationNameRequired"] = "Chaque application du workspace doit avoir un nom.",
        ["DefaultWorkspaceName"] = "Mon workspace",
        ["EditedWorkspaceMismatch"] = "Le workspace édité ne correspond pas au workspace actif.",
        ["DefineShortcut"] = "Définir un raccourci",
        ["InterventionShortcutRequiredFormat"] = "Choisissez un raccourci pour l’intervention « {0} ».",
        ["LaunchTargetUnavailable"] = "Cette fenêtre ne fournit pas de cible de lancement exploitable.",
        ["MonitorFormat"] = "Écran {0} · {1}",
        ["NewSpaceNameFormat"] = "Nouvel espace {0}",
        ["NoActiveWorkspace"] = "Aucun workspace n’est actif.",
        ["NoApplicationSelected"] = "Aucune application n’a été sélectionnée.",
        ["PrimaryMonitorFormat"] = "Écran principal · {0}",
        ["RoleShortcutTitleFormat"] = "Raccourci de « {0} »",
        ["WorkspaceAlreadyExists"] = "Ce workspace existe déjà dans le catalogue.",
        ["WorkspaceNotInCatalog"] = "Le workspace sélectionné n’appartient pas au catalogue.",
        ["WorkspaceShortcutConflictFormat"] = "Le raccourci « {0} » est déjà utilisé par un autre workspace.",
        ["WorkspaceShortcutTitle"] = "Raccourci du workspace",
        ["WorkspaceNameRequired"] = "Donnez un nom au workspace avant de l’enregistrer.",
    };

    public static TestTextLocalizer Instance { get; } = new();

    public string this[string key] => Texts[key];

    public string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.InvariantCulture, this[key], arguments);
}
