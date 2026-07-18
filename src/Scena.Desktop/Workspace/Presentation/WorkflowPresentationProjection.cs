using System.Collections.ObjectModel;
using Scena.Desktop.Programs.Icons;
using Scena.Workflows.Model;

namespace Scena.Desktop.Workspace.Presentation;

public sealed class WorkflowPresentationProjection(IProgramIconProvider iconProvider) : IWorkflowPresentationProjection
{
    public Workflow? ActiveWorkflow { get; private set; }

    public string ActiveWorkflowName { get; private set; } = "Scena";

    public string Summary { get; private set; } = "Initialisation…";

    public ObservableCollection<WorkflowInterventionViewModel> Interventions { get; } = [];

    public bool HasInterventions => Interventions.Count > 0;

    public void Refresh(Workflow workflow)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        ActiveWorkflow = workflow;
        ActiveWorkflowName = workflow.Name.Value;

        ReplaceInterventions(workflow.Roles
            .Where(role => role.IsIntervention)
            .Select(role => new WorkflowInterventionViewModel(role, iconProvider)));

        WorkflowRole[] persistentRoles = workflow.Roles
            .Where(role => !role.IsIntervention)
            .ToArray();
        int monitorCount = persistentRoles
            .Select(role => role.Placement.Monitor)
            .Distinct()
            .Count();

        Summary = workflow.Roles.Count == 0
            ? "Workspace vide · ajoutez une application"
            : $"{monitorCount} écran{(monitorCount > 1 ? "s" : string.Empty)} · " +
              $"{persistentRoles.Length} application{(persistentRoles.Length > 1 ? "s" : string.Empty)} · " +
              $"{Interventions.Count} intervention{(Interventions.Count > 1 ? "s" : string.Empty)}";
    }

    private void ReplaceInterventions(IEnumerable<WorkflowInterventionViewModel> interventions)
    {
        Interventions.Clear();
        foreach (WorkflowInterventionViewModel intervention in interventions)
        {
            Interventions.Add(intervention);
        }
    }
}
