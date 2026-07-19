using Scena.Desktop.Updates.Model;

namespace Scena.Desktop.Updates.Download;

public interface IUpdatePackageDownloader
{
    Task<string> DownloadVerifiedAsync(UpdateRelease release, CancellationToken cancellationToken = default);
}
