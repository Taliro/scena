using Scena.Desktop.WorkspaceExecution.Planning;

namespace Scena.Desktop.AdaptiveTracking;

public interface IAdaptiveLayoutTracker : IDisposable
{
    void Update(IReadOnlyList<WorkspaceMoveTarget> appliedTargets);
}
