using Microsoft.UI.Xaml;

namespace Scena.Desktop.Shell.ShortcutRouting;

public interface IGlobalShortcutCoordinator
{
    void Attach(Window window, Func<Task> openSwitcherAsync);

    void Suspend();

    void Reactivate();

    Task ShutdownAsync(CancellationToken cancellationToken = default);
}
