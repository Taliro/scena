using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Localization;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace.Editing;

public sealed class WorkflowEditorFactory(
    IKeyboardShortcutParser shortcutParser,
    IProgramIconProvider iconProvider,
    ITextLocalizer text) : IWorkflowEditorFactory
{
    public WorkflowEditorViewModel Create(Workflow workflow) => new(workflow, shortcutParser, iconProvider, text);
}
