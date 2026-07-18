using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Desktop.WorkflowExecution.Planning;

namespace Scena.Desktop.AdaptiveTracking.Grouping;

public interface IAdaptiveWindowGroupStrategy
{
    IReadOnlyList<AdaptiveWindowGroup> Infer(IReadOnlyList<WorkflowMoveTarget> appliedTargets);
}
