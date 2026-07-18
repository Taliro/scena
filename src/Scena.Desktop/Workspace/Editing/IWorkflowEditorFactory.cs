using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace.Editing;

public interface IWorkflowEditorFactory
{
    WorkflowEditorViewModel Create(Workflow workflow);
}
