using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Updates.Discovery;
using Scena.Desktop.Updates.Download;
using Scena.Desktop.Updates.Installation;
using Scena.Desktop.Updates.Model;
using Scena.Desktop.Updates.Prompt;
using Scena.Desktop.Updates.Versions;

namespace Scena.Desktop.Updates.Coordination;

public sealed class AutoUpdateCoordinator(
    IInstallationDetector installationDetector,
    IUpdateReleaseSource releaseSource,
    ICurrentVersionProvider currentVersionProvider,
    IUpdateVersionPolicy versionPolicy,
    IUpdateConsentPrompt consentPrompt,
    IUpdatePackageDownloader packageDownloader,
    IUpdateInstaller installer,
    IDiagnosticLogger log,
    IActivityLogger activity) : IAutoUpdateCoordinator
{
    public async Task<bool> RunAsync(CancellationToken cancellationToken = default)
    {
        if (!installationDetector.IsInstalled)
        {
            log.Info("Automatic update skipped because Scena is not running from an installed copy.");
            return false;
        }

        log.Info($"Checking GitHub for updates. CurrentVersion={currentVersionProvider.Current}.");
        UpdateRelease? release = await releaseSource.GetLatestAsync(cancellationToken);
        if (release is null || !versionPolicy.IsNewer(release.Version, currentVersionProvider.Current))
        {
            log.Info("Scena is up to date.");
            return false;
        }

        activity.Record("Update available", $"version={release.Version}; tag={release.Tag}.");
        if (!await consentPrompt.RequestAsync(release))
        {
            activity.Record("Update postponed", $"version={release.Version}.");
            return false;
        }

        activity.Record("Update accepted", $"version={release.Version}.");
        string setupPath = await packageDownloader.DownloadVerifiedAsync(release, cancellationToken);
        log.Info($"Scena update verified. Version={release.Version}; setup={setupPath}.");
        installer.Start(setupPath);
        activity.Record("Update installer started", $"version={release.Version}.");
        return true;
    }
}
