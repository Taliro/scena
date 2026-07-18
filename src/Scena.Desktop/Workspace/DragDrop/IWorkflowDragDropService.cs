using Windows.ApplicationModel.DataTransfer;
using Scena.Desktop.Discovery;
using Scena.Desktop.Workspace.Editing;

namespace Scena.Desktop.Workspace.DragDrop;

public interface IWorkflowDragDropService
{
    void StartObservedWindow(DataPackage data, ObservedWindowViewModel window);

    void StartWorkflowRole(DataPackage data, WorkflowRoleEditorViewModel role);

    bool CanDrop(DataPackageView data);

    bool Drop(
        DataPackageView data,
        WorkflowEditorViewModel editor,
        WorkflowRoleEditorViewModel? beforeRole = null);
}
