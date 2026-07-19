using Scena.Desktop.Workspaces.Editing;
using Scena.Desktop.Workspaces.LayoutDesign;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces.Sessions;

public interface IWorkspaceEditorSession : IDisposable
{
    event Action? Changed;

    WorkspaceEditorViewModel Editor { get; }

    WorkspaceLayoutDesignViewModel LayoutDesign { get; }

    bool IsOpen { get; }

    void Reset(Workspace workspace);

    void Open(Workspace workspace);

    Workspace Build();
}
