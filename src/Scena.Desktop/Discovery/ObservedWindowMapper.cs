using Scena.AgentControl.Snapshots;
using Scena.Desktop.Programs.Capture;
using Scena.Desktop.Programs.Icons;

namespace Scena.Desktop.Discovery;

public sealed class ObservedWindowMapper(
    IProgramIconProvider iconProvider,
    IObservedProgramCapture programCapture) : IObservedWindowMapper
{
    public ObservedWindowViewModel Map(WindowSnapshot window, Func<string, Task> activateAsync)
    {
        ObservedProgramCapture capture = programCapture.Capture(window);
        return new(
            window.Handle,
            window.Title,
            window.ClassName,
            window.ExecutablePath,
            window.ProcessId,
            activateAsync,
            iconProvider.GetIcon(window.ExecutablePath),
            capture.LaunchTarget,
            capture.LaunchKind,
            capture.WindowMatch);
    }
}
