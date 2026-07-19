namespace Scena.Desktop.Updates.Coordination;

public interface IAutoUpdateCoordinator
{
    Task<bool> RunAsync(CancellationToken cancellationToken = default);
}
