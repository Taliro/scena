using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Desktop.WorkspaceExecution.Planning;

namespace Scena.Desktop.AdaptiveTracking.Grouping;

public interface IAdaptiveWindowGroupStrategy
{
    IReadOnlyList<AdaptiveWindowGroup> Infer(IReadOnlyList<WorkspaceMoveTarget> appliedTargets);
}
