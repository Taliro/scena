using Scena.Workspaces.Model;

namespace Scena.Desktop.Interventions.Runtime;

public interface IInterventionController
{
    Task<InterventionToggleResult> ActivateAsync(
        WorkspaceRole role,
        CancellationToken cancellationToken = default);

    Task<InterventionToggleResult> ToggleAsync(
        WorkspaceRole role,
        CancellationToken cancellationToken = default);

    Task CloseAllAsync(CancellationToken cancellationToken = default);

    Task RestoreAllAsync(CancellationToken cancellationToken = default);
}
