using Scena.Desktop.WorkflowExecution.Planning;

namespace Scena.Desktop.AdaptiveTracking;

public interface IAdaptiveLayoutTracker : IDisposable
{
    void Update(IReadOnlyList<WorkflowMoveTarget> appliedTargets);
}
