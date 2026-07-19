using Windows.ApplicationModel.DataTransfer;
using Scena.Desktop.Discovery;
using Scena.Desktop.Workspaces.Editing;

namespace Scena.Desktop.Workspaces.DragDrop;

public interface IWorkspaceDragDropService
{
    void StartObservedWindow(DataPackage data, ObservedWindowViewModel window);

    void StartWorkspaceRole(DataPackage data, WorkspaceRoleEditorViewModel role);

    bool CanDrop(DataPackageView data);

    bool Drop(
        DataPackageView data,
        WorkspaceEditorViewModel editor,
        WorkspaceRoleEditorViewModel? beforeRole = null);
}
