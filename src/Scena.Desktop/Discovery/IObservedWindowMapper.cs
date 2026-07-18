using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.Discovery;

public interface IObservedWindowMapper
{
    ObservedWindowViewModel Map(WindowSnapshot window, Func<string, Task> activateAsync);
}
