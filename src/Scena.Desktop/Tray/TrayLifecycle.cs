using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Scena.Desktop.Tray.NotificationArea;

namespace Scena.Desktop.Tray;

public sealed class TrayLifecycle(ITrayNotificationArea notificationArea) : ITrayLifecycle
{
    private Window? _window;
    private bool _shutdownStarted;

    public event EventHandler? QuitRequested;

    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (_window is not null)
        {
            throw new InvalidOperationException("The tray lifecycle is already attached to a window.");
        }

        _window = window;
        window.AppWindow.Closing += OnWindowClosing;
        notificationArea.OpenRequested += OnOpenRequested;
        notificationArea.QuitRequested += OnQuitRequested;
        notificationArea.Attach(WinRT.Interop.WindowNative.GetWindowHandle(window));
    }

    public void BeginShutdown()
    {
        if (_shutdownStarted)
        {
            return;
        }

        _shutdownStarted = true;
        if (_window is not null)
        {
            _window.AppWindow.Closing -= OnWindowClosing;
        }

        notificationArea.OpenRequested -= OnOpenRequested;
        notificationArea.QuitRequested -= OnQuitRequested;
        notificationArea.Dispose();
    }

    public void Dispose()
    {
        BeginShutdown();
        _window = null;
        GC.SuppressFinalize(this);
    }

    private void OnWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_shutdownStarted)
        {
            return;
        }

        args.Cancel = true;
        sender.Hide();
    }

    private void OnOpenRequested(object? sender, EventArgs args)
    {
        if (_window is null || _shutdownStarted)
        {
            return;
        }

        _window.AppWindow.Show(activateWindow: true);
        _window.Activate();
    }

    private void OnQuitRequested(object? sender, EventArgs args) => QuitRequested?.Invoke(this, EventArgs.Empty);
}
