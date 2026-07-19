using Scena.Desktop.Updates.Model;

namespace Scena.Desktop.Updates.Discovery;

public interface IUpdateReleaseSource
{
    Task<UpdateRelease?> GetLatestAsync(CancellationToken cancellationToken = default);
}
