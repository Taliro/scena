using System.Collections.ObjectModel;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Localization;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces.Presentation;

public sealed class WorkspacePresentationProjection(
    IProgramIconProvider iconProvider,
    ITextLocalizer text) : IWorkspacePresentationProjection
{
    public Workspace? ActiveWorkspace { get; private set; }

    public string ActiveWorkspaceName { get; private set; } = "Scena";

    public string Summary { get; private set; } = text["Initializing"];

    public ObservableCollection<WorkspaceInterventionViewModel> Interventions { get; } = [];

    public bool HasInterventions => Interventions.Count > 0;

    public void Refresh(Workspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ActiveWorkspace = workspace;
        ActiveWorkspaceName = workspace.Name.Value;

        ReplaceInterventions(workspace.Roles
            .Where(role => role.IsIntervention)
            .Select(role => new WorkspaceInterventionViewModel(role, iconProvider)));

        WorkspaceRole[] persistentRoles = workspace.Roles
            .Where(role => !role.IsIntervention)
            .ToArray();
        int monitorCount = persistentRoles
            .Select(role => role.Placement.Monitor)
            .Distinct()
            .Count();

        Summary = workspace.Roles.Count == 0
            ? text["EmptyWorkspace"]
            : text.Format(
                "WorkspaceSummaryFormat",
                monitorCount,
                persistentRoles.Length,
                Interventions.Count);
    }

    private void ReplaceInterventions(IEnumerable<WorkspaceInterventionViewModel> interventions)
    {
        Interventions.Clear();
        foreach (WorkspaceInterventionViewModel intervention in interventions)
        {
            Interventions.Add(intervention);
        }
    }
}
