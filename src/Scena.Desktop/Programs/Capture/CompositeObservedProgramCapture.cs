using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Programs.Capture;

public sealed class CompositeObservedProgramCapture(
    IEnumerable<IObservedProgramCaptureStrategy> strategies) : IObservedProgramCapture
{
    private readonly IReadOnlyList<IObservedProgramCaptureStrategy> _strategies = strategies.ToArray();

    public ObservedProgramCapture Capture(WindowSnapshot window)
    {
        ArgumentNullException.ThrowIfNull(window);
        foreach (IObservedProgramCaptureStrategy strategy in _strategies)
        {
            ObservedProgramCapture? capture = strategy.TryCapture(window);
            if (capture is not null)
            {
                return capture;
            }
        }

        string launchTarget = !string.IsNullOrWhiteSpace(window.ExecutablePath)
            ? window.ExecutablePath
            : throw new InvalidOperationException("The observed window has no launch target.");
        return new ObservedProgramCapture(
            launchTarget,
            ProgramLaunchKind.Executable,
            CreateWindowMatch(window));
    }

    internal static WindowMatchCriteria CreateWindowMatch(WindowSnapshot window) => new(
        string.IsNullOrWhiteSpace(window.ClassName) ? null : window.ClassName,
        string.IsNullOrWhiteSpace(window.Title) ? null : window.Title);
}
