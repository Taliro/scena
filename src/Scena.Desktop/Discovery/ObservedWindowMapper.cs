using Scena.AgentControl.Snapshots;
using Scena.Desktop.Programs.Icons;

namespace Scena.Desktop.Discovery;

public sealed class ObservedWindowMapper(IProgramIconProvider iconProvider) : IObservedWindowMapper
{
    public ObservedWindowViewModel Map(WindowSnapshot window, Func<string, Task> activateAsync) =>
        new(
            window.Handle,
            window.Title,
            window.ClassName,
            window.ExecutablePath,
            window.ProcessId,
            activateAsync,
            iconProvider.GetIcon(window.ExecutablePath));
}
