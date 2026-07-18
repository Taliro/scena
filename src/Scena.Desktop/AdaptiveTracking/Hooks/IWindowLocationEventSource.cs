namespace Scena.Desktop.AdaptiveTracking.Hooks;

public interface IWindowLocationEventSource : IDisposable
{
    event EventHandler<WindowLocationChangedEventArgs>? LocationChanged;

    void UpdateTrackedHandles(IEnumerable<string> windowHandles);
}
