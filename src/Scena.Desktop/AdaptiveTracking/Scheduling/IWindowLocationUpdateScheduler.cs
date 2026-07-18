using Scena.Desktop.AdaptiveTracking.Hooks;

namespace Scena.Desktop.AdaptiveTracking.Scheduling;

public interface IWindowLocationUpdateScheduler : IDisposable
{
    event EventHandler<WindowLocationChangedEventArgs>? UpdateReady;

    void Schedule(WindowLocationChangedEventArgs update);

    void Clear();
}
