using System.Collections.ObjectModel;

namespace Scena.Desktop.Discovery.Monitors;

public interface IObservedMonitorSource
{
    ReadOnlyObservableCollection<ObservedMonitorViewModel> Monitors { get; }
}
