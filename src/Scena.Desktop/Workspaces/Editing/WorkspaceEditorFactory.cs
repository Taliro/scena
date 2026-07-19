using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Localization;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces.Editing;

public sealed class WorkspaceEditorFactory(
    IKeyboardShortcutParser shortcutParser,
    IProgramIconProvider iconProvider,
    ITextLocalizer text) : IWorkspaceEditorFactory
{
    public WorkspaceEditorViewModel Create(Workspace workspace) => new(workspace, shortcutParser, iconProvider, text);
}
