using Scena.AgentControl.Snapshots;
using Scena.Workflows.Programs;

namespace Scena.Desktop.Interventions.Runtime.Matching;

public interface IInterventionWindowMatchStrategy
{
    WindowSnapshot? FindMatch(
        ProgramReference program,
        IEnumerable<WindowSnapshot> windows,
        IReadOnlySet<string> excludedHandles);
}
