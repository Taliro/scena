using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Workspaces.Catalog;
using Scena.Desktop.Workspaces.Editing;
using Scena.Desktop.Workspaces.LayoutDesign;
using Scena.Desktop.Workspaces.Presentation;
using Scena.Desktop.Workspaces.Sessions;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces;

public sealed class WorkspaceViewModel : ObservableObject, IDisposable
{
    private readonly IWorkspaceCatalog _catalog;
    private readonly IWorkspaceEditorSession _editorSession;
    private readonly IWorkspacePresentationProjection _presentation;
    private bool _isCreating;
    private bool _disposed;

    public WorkspaceViewModel(
        IWorkspaceCatalog catalog,
        IWorkspaceEditorSession editorSession,
        IWorkspacePresentationProjection presentation)
    {
        _catalog = catalog;
        _editorSession = editorSession;
        _presentation = presentation;
        _catalog.ActiveWorkspaceChanged += OnActiveWorkspaceChanged;
        _editorSession.Changed += OnEditorSessionChanged;
    }

    public event Action<Workspace>? ActiveWorkspaceChanged;

    public ObservableCollection<WorkspaceTabViewModel> Workspaces => _catalog.Workspaces;

    public ObservableCollection<WorkspaceInterventionViewModel> Interventions => _presentation.Interventions;

    public bool HasInterventions => _presentation.HasInterventions;

    public WorkspaceEditorViewModel Editor => _editorSession.Editor;

    public WorkspaceLayoutDesignViewModel LayoutDesign => _editorSession.LayoutDesign;

    public Workspace? ActiveWorkspace => _presentation.ActiveWorkspace;

    public string ActiveWorkspaceName => _presentation.ActiveWorkspaceName;

    public string Summary => _presentation.Summary;

    public bool IsEditorOpen => _editorSession.IsOpen;

    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _catalog.InitializeAsync(cancellationToken);

    public void BeginCreate()
    {
        Workspace draft = _catalog.CreateDraft();
        _isCreating = true;
        _editorSession.Open(draft);
    }

    public void OpenEditor()
    {
        if (_presentation.ActiveWorkspace is Workspace workspace)
        {
            _isCreating = false;
            _editorSession.Open(workspace);
        }
    }

    public void CancelEditor()
    {
        _isCreating = false;
        if (_presentation.ActiveWorkspace is Workspace workspace)
        {
            _editorSession.Reset(workspace);
        }
    }

    public async Task SaveEditorAsync(CancellationToken cancellationToken = default)
    {
        Workspace workspace = _editorSession.Build();
        if (_isCreating)
        {
            await _catalog.AddAsync(workspace, cancellationToken);
            _isCreating = false;
            return;
        }

        await _catalog.SaveActiveAsync(workspace, cancellationToken);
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
        _catalog.ActiveWorkspaceChanged -= OnActiveWorkspaceChanged;
        _editorSession.Changed -= OnEditorSessionChanged;
        _editorSession.Dispose();
        GC.SuppressFinalize(this);
    }

    private void OnActiveWorkspaceChanged(Workspace workspace)
    {
        _editorSession.Reset(workspace);
        _presentation.Refresh(workspace);
        OnPropertyChanged(nameof(ActiveWorkspace));
        OnPropertyChanged(nameof(ActiveWorkspaceName));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HasInterventions));
        ActiveWorkspaceChanged?.Invoke(workspace);
    }

    private void OnEditorSessionChanged()
    {
        OnPropertyChanged(nameof(Editor));
        OnPropertyChanged(nameof(LayoutDesign));
        OnPropertyChanged(nameof(IsEditorOpen));
    }
}
