namespace Scena.Desktop.Shell.Switcher;

public interface IWorkspaceSwitcher
{
    Task ToggleAsync(CancellationToken cancellationToken = default);
}
