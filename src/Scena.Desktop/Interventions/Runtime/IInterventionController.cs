using Scena.Workflows.Model;

namespace Scena.Desktop.Interventions.Runtime;

public interface IInterventionController
{
    Task<InterventionToggleResult> ActivateAsync(
        WorkflowRole role,
        CancellationToken cancellationToken = default);

    Task<InterventionToggleResult> ToggleAsync(
        WorkflowRole role,
        CancellationToken cancellationToken = default);

    Task CloseAllAsync(CancellationToken cancellationToken = default);

    Task RestoreAllAsync(CancellationToken cancellationToken = default);
}
