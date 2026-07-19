using Scena.Desktop.Discovery;

namespace Scena.Desktop.Workspaces.Interaction;

public interface IObservedWindowFilter
{
    IReadOnlyList<ObservedWindowViewModel> Filter(
        IEnumerable<ObservedWindowViewModel> windows,
        string query);
}
