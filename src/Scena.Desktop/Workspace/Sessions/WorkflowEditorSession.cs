using Scena.Desktop.Workspace.Editing;
using Scena.Desktop.Workspace.LayoutDesign;
using Scena.Desktop.Localization;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;

namespace Scena.Desktop.Workspace.Sessions;

public sealed class WorkflowEditorSession : IWorkflowEditorSession
{
    private readonly IWorkflowEditorFactory _editorFactory;
    private readonly IWorkflowLayoutDesignFactory _layoutDesignFactory;
    private bool _disposed;

    public WorkflowEditorSession(
        IWorkflowEditorFactory editorFactory,
        IWorkflowLayoutDesignFactory layoutDesignFactory,
        ITextLocalizer text)
    {
        _editorFactory = editorFactory;
        _layoutDesignFactory = layoutDesignFactory;
        Editor = editorFactory.Create(Workflow.Create(new WorkflowName(text["NewWorkspaceName"])));
        LayoutDesign = layoutDesignFactory.Create(Editor);
    }

    public event Action? Changed;

    public WorkflowEditorViewModel Editor { get; private set; }

    public WorkflowLayoutDesignViewModel LayoutDesign { get; private set; }

    public bool IsOpen { get; private set; }

    public void Reset(Workflow workflow) => Replace(workflow, isOpen: false);

    public void Open(Workflow workflow) => Replace(workflow, isOpen: true);

    public Workflow Build()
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

    private void Replace(Workflow workflow, bool isOpen)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(workflow);

        WorkflowEditorViewModel editor = _editorFactory.Create(workflow);
        WorkflowLayoutDesignViewModel layoutDesign = _layoutDesignFactory.Create(editor);
        WorkflowLayoutDesignViewModel previousLayoutDesign = LayoutDesign;

        Editor = editor;
        LayoutDesign = layoutDesign;
        IsOpen = isOpen;
        previousLayoutDesign.Dispose();
        Changed?.Invoke();
    }
}
