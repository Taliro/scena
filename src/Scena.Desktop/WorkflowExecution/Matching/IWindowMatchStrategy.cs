using Scena.AgentControl.Snapshots;
using Scena.Workflows.Programs;

namespace Scena.Desktop.WorkflowExecution.Matching;

public interface IWindowMatchStrategy
{
    WindowSnapshot? FindMatch(
        ProgramReference program,
        IEnumerable<WindowSnapshot> windows,
        IReadOnlySet<string> excludedHandles);
}
