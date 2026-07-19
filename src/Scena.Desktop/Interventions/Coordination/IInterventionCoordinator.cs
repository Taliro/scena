using Scena.Workspaces.Model;

namespace Scena.Desktop.Interventions.Coordination;

public interface IInterventionCoordinator
{
    Task ActivateAsync(WorkspaceRole role, CancellationToken cancellationToken = default);

    Task ToggleAsync(WorkspaceRole role, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);
}
