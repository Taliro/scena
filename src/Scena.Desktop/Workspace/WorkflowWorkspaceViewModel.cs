using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Workspace.Catalog;
using Scena.Desktop.Workspace.Editing;
using Scena.Desktop.Workspace.LayoutDesign;
using Scena.Desktop.Workspace.Presentation;
using Scena.Desktop.Workspace.Sessions;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace;

public sealed class WorkflowWorkspaceViewModel : ObservableObject, IDisposable
{
    private readonly IWorkflowCatalog _catalog;
    private readonly IWorkflowEditorSession _editorSession;
    private readonly IWorkflowPresentationProjection _presentation;
    private bool _isCreating;
    private bool _disposed;

    public WorkflowWorkspaceViewModel(
        IWorkflowCatalog catalog,
        IWorkflowEditorSession editorSession,
        IWorkflowPresentationProjection presentation)
    {
        _catalog = catalog;
        _editorSession = editorSession;
        _presentation = presentation;
        _catalog.ActiveWorkflowChanged += OnActiveWorkflowChanged;
        _editorSession.Changed += OnEditorSessionChanged;
    }

    public event Action<Workflow>? ActiveWorkflowChanged;

    public ObservableCollection<WorkflowTabViewModel> Workflows => _catalog.Workflows;

    public ObservableCollection<WorkflowInterventionViewModel> Interventions => _presentation.Interventions;

    public bool HasInterventions => _presentation.HasInterventions;

    public WorkflowEditorViewModel Editor => _editorSession.Editor;

    public WorkflowLayoutDesignViewModel LayoutDesign => _editorSession.LayoutDesign;

    public Workflow? ActiveWorkflow => _presentation.ActiveWorkflow;

    public string ActiveWorkflowName => _presentation.ActiveWorkflowName;

    public string Summary => _presentation.Summary;

    public bool IsEditorOpen => _editorSession.IsOpen;

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _catalog.InitializeAsync(cancellationToken);

    public void BeginCreate()
    {
        Workflow draft = _catalog.CreateDraft();
        _isCreating = true;
        _editorSession.Open(draft);
    }

    public void OpenEditor()
    {
        if (_presentation.ActiveWorkflow is Workflow workflow)
        {
            _isCreating = false;
            _editorSession.Open(workflow);
        }
    }

    public void CancelEditor()
    {
        _isCreating = false;
        if (_presentation.ActiveWorkflow is Workflow workflow)
        {
            _editorSession.Reset(workflow);
        }
    }

    public async Task SaveEditorAsync(CancellationToken cancellationToken = default)
    {
        Workflow workflow = _editorSession.Build();
        if (_isCreating)
        {
            await _catalog.AddAsync(workflow, cancellationToken);
            _isCreating = false;
            return;
        }

        await _catalog.SaveActiveAsync(workflow, cancellationToken);
    }

    public async Task DeleteActiveAsync(CancellationToken cancellationToken = default) =>
        _ = await _catalog.DeleteActiveAsync(cancellationToken);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _catalog.ActiveWorkflowChanged -= OnActiveWorkflowChanged;
        _editorSession.Changed -= OnEditorSessionChanged;
        _editorSession.Dispose();
        GC.SuppressFinalize(this);
    }

    private void OnActiveWorkflowChanged(Workflow workflow)
    {
        _editorSession.Reset(workflow);
        _presentation.Refresh(workflow);
        OnPropertyChanged(nameof(ActiveWorkflow));
        OnPropertyChanged(nameof(ActiveWorkflowName));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HasInterventions));
        ActiveWorkflowChanged?.Invoke(workflow);
    }

    private void OnEditorSessionChanged()
    {
        OnPropertyChanged(nameof(Editor));
        OnPropertyChanged(nameof(LayoutDesign));
        OnPropertyChanged(nameof(IsEditorOpen));
    }
}
