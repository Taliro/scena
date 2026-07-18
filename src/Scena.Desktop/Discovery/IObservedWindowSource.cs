namespace Scena.Desktop.Discovery;

public interface IObservedWindowSource
{
    event EventHandler? WindowActivated;

    IReadOnlyList<ObservedWindowViewModel> AvailableWindows { get; }

    Task RefreshAsync(CancellationToken cancellationToken = default);
}
