using Scena.AgentControl.Snapshots;
using Scena.Workflows.Programs;

namespace Scena.Desktop.WorkflowExecution.Matching;

public interface IStatefulWindowMatchStrategy
{
    bool CanHandle(ProgramReference program);

    WindowSnapshot? FindMatch(
        ProgramReference program,
        IEnumerable<WindowSnapshot> windows,
        IReadOnlySet<string> excludedHandles);
}
