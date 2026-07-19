using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces.Editing;

public interface IWorkspaceEditorFactory
{
    WorkspaceEditorViewModel Create(Workspace workspace);
}
