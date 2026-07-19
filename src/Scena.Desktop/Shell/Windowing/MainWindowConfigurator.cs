using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace Scena.Desktop.Shell.Windowing;

public sealed class MainWindowConfigurator : IMainWindowConfigurator
{
    public void Configure(Window window, UIElement titleBar)
    {
        string iconPath = Path.Combine(AppContext.BaseDirectory, "Brand", "Scena.ico");
        if (File.Exists(iconPath))
        {
            window.AppWindow.SetIcon(iconPath);
        }

        window.ExtendsContentIntoTitleBar = true;
        window.SetTitleBar(titleBar);
        window.AppWindow.Title = "Scena";
        window.AppWindow.Resize(new SizeInt32(1280, 820));
        window.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Standard;
    }
}
