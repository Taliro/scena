using Scena.Desktop.Workspaces.Editing;

namespace Scena.Desktop.Workspaces.LayoutDesign;

public interface IWorkspaceLayoutDesignFactory
{
    WorkspaceLayoutDesignViewModel Create(WorkspaceEditorViewModel editor);
}
