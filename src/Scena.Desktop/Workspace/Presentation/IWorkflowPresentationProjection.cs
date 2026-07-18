using System.Collections.ObjectModel;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace.Presentation;

public interface IWorkflowPresentationProjection
{
    Workflow? ActiveWorkflow { get; }

    string ActiveWorkflowName { get; }

    string Summary { get; }

    ObservableCollection<WorkflowInterventionViewModel> Interventions { get; }

    bool HasInterventions { get; }

    void Refresh(Workflow workflow);
}
