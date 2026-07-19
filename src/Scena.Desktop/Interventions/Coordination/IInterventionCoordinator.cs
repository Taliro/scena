using Scena.Workflows.Model;

namespace Scena.Desktop.Interventions.Coordination;

public interface IInterventionCoordinator
{
    Task ActivateAsync(WorkflowRole role, CancellationToken cancellationToken = default);

    Task ToggleAsync(WorkflowRole role, CancellationToken cancellationToken = default);

    Task ShutdownAsync(CancellationToken cancellationToken = default);
}
