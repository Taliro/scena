using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Programs.Icons;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace.Editing;

public sealed class WorkflowEditorFactory(
    IKeyboardShortcutParser shortcutParser,
    IProgramIconProvider iconProvider) : IWorkflowEditorFactory
{
    public WorkflowEditorViewModel Create(Workflow workflow) => new(workflow, shortcutParser, iconProvider);
}
