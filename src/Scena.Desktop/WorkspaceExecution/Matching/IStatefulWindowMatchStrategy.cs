using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.WorkspaceExecution.Matching;

public interface IStatefulWindowMatchStrategy
{
    bool CanHandle(ProgramReference program);

    WindowSnapshot? FindMatch(
        ProgramReference program,
        IEnumerable<WindowSnapshot> windows,
        IReadOnlySet<string> excludedHandles);
}
