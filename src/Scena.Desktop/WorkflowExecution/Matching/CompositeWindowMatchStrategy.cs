using Scena.AgentControl.Snapshots;
using Scena.Workflows.Programs;

namespace Scena.Desktop.WorkflowExecution.Matching;

public sealed class CompositeWindowMatchStrategy(
    ProgramWindowMatchStrategy fallback,
    IEnumerable<IStatefulWindowMatchStrategy> statefulStrategies) : IWindowMatchStrategy
{
    private readonly IReadOnlyList<IStatefulWindowMatchStrategy> _statefulStrategies =
        statefulStrategies.ToArray();

    public WindowSnapshot? FindMatch(
        ProgramReference program,
        IEnumerable<WindowSnapshot> windows,
        IReadOnlySet<string> excludedHandles)
    {
        ArgumentNullException.ThrowIfNull(program);
        IStatefulWindowMatchStrategy? strategy = _statefulStrategies.FirstOrDefault(candidate =>
            candidate.CanHandle(program));
        return strategy is null
            ? fallback.FindMatch(program, windows, excludedHandles)
            : strategy.FindMatch(program, windows, excludedHandles);
    }
}
