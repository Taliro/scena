using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace;

public sealed class WorkflowTabViewModel : ObservableObject
{
    private Workflow _workflow;
    private bool _isActive;

    public WorkflowTabViewModel(Workflow workflow, Func<WorkflowTabViewModel, Task> selectAsync)
    {
        _workflow = workflow ?? throw new ArgumentNullException(nameof(workflow));
        SelectCommand = new AsyncRelayCommand(() => selectAsync(this));
    }

    public Workflow Workflow
    {
        get => _workflow;
        private set
        {
            if (SetProperty(ref _workflow, value))
            {
                OnPropertyChanged(nameof(Name));
            }
        }
    }

    public string Name => Workflow.Name.Value;

    public IAsyncRelayCommand SelectCommand { get; }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public void Update(Workflow workflow)
    {
        Workflow = workflow ?? throw new ArgumentNullException(nameof(workflow));
    }
}
