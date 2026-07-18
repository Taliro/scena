using Microsoft.UI.Xaml;

namespace Scena.Desktop.Shell.Windowing;

public interface IMainWindowConfigurator
{
    void Configure(Window window, UIElement titleBar);
}
