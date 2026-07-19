using Scena.Desktop.Workspaces.Editing;
using Scena.Desktop.Workspaces.LayoutDesign;
using Scena.Desktop.Localization;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;

namespace Scena.Desktop.Workspaces.Sessions;

public sealed class WorkspaceEditorSession : IWorkspaceEditorSession
{
    private readonly IWorkspaceEditorFactory _editorFactory;
    private readonly IWorkspaceLayoutDesignFactory _layoutDesignFactory;
    private bool _disposed;

    public WorkspaceEditorSession(
        IWorkspaceEditorFactory editorFactory,
        IWorkspaceLayoutDesignFactory layoutDesignFactory,
        ITextLocalizer text)
    {
        _editorFactory = editorFactory;
        _layoutDesignFactory = layoutDesignFactory;
        Editor = editorFactory.Create(Workspace.Create(new WorkspaceName(text["NewWorkspaceName"])));
        LayoutDesign = layoutDesignFactory.Create(Editor);
    }

    public event Action? Changed;

    public WorkspaceEditorViewModel Editor { get; private set; }

    public WorkspaceLayoutDesignViewModel LayoutDesign { get; private set; }

    public bool IsOpen { get; private set; }

    public void Reset(Workspace workspace) => Replace(workspace, isOpen: false);

    public void Open(Workspace workspace) => Replace(workspace, isOpen: true);

    public Workspace Build()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return Editor.Build();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        LayoutDesign.Dispose();
        GC.SuppressFinalize(this);
    }

    private void Replace(Workspace workspace, bool isOpen)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(workspace);

        WorkspaceEditorViewModel editor = _editorFactory.Create(workspace);
        WorkspaceLayoutDesignViewModel layoutDesign = _layoutDesignFactory.Create(editor);
        WorkspaceLayoutDesignViewModel previousLayoutDesign = LayoutDesign;

        Editor = editor;
        LayoutDesign = layoutDesign;
        IsOpen = isOpen;
        previousLayoutDesign.Dispose();
        Changed?.Invoke();
    }
}
