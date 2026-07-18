using Scena.Desktop.Workspace.Editing;
using Scena.Desktop.Workspace.LayoutDesign;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace.Sessions;

public interface IWorkflowEditorSession : IDisposable
{
    event Action? Changed;

    WorkflowEditorViewModel Editor { get; }

    WorkflowLayoutDesignViewModel LayoutDesign { get; }

    bool IsOpen { get; }

    void Reset(Workflow workflow);

    void Open(Workflow workflow);

    Workflow Build();
}
