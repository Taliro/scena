using System.Collections.ObjectModel;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Workspaces.Presentation;

public interface IWorkspacePresentationProjection
{
    Workspace? ActiveWorkspace { get; }

    string ActiveWorkspaceName { get; }

    string Summary { get; }

    ObservableCollection<WorkspaceInterventionViewModel> Interventions { get; }

    bool HasInterventions { get; }

    void Refresh(Workspace workspace);
}
