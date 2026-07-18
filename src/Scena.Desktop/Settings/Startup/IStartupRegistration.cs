namespace Scena.Desktop.Settings.Startup;

public interface IStartupRegistration
{
    bool IsEnabled();

    void SetEnabled(bool enabled);
}
