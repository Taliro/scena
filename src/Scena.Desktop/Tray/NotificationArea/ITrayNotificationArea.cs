namespace Scena.Desktop.Tray.NotificationArea;

public interface ITrayNotificationArea : IDisposable
{
    event EventHandler? OpenRequested;

    event EventHandler? QuitRequested;

    void Attach(nint windowHandle);
}
