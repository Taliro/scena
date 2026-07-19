using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces;

public sealed class WorkspaceTabViewModel : ObservableObject
{
    private Workspace _workspace;
    private bool _isActive;

    public WorkspaceTabViewModel(Workspace workspace, Func<WorkspaceTabViewModel, Task> selectAsync)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        SelectCommand = new AsyncRelayCommand(() => selectAsync(this));
    }

    public Workspace Workspace
    {
        get => _workspace;
        private set
        {
            if (SetProperty(ref _workspace, value))
            {
                OnPropertyChanged(nameof(Name));
            }
        }
    }

    public string Name => Workspace.Name.Value;

    public IAsyncRelayCommand SelectCommand { get; }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public void Update(Workspace workspace)
    {
        Workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
    }
}
