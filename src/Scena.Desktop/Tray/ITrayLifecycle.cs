using Microsoft.UI.Xaml;

namespace Scena.Desktop.Tray;

public interface ITrayLifecycle : IDisposable
{
    event EventHandler? QuitRequested;

    void Attach(Window window);

    void BeginShutdown();
}
