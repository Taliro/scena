using Scena.Desktop.Workspace.Editing;

namespace Scena.Desktop.Workspace.LayoutDesign;

public interface IWorkflowLayoutDesignFactory
{
    WorkflowLayoutDesignViewModel Create(WorkflowEditorViewModel editor);
}
