using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Updates.Coordination;
using Scena.Desktop.Updates.Discovery;
using Scena.Desktop.Updates.Download;
using Scena.Desktop.Updates.Installation;
using Scena.Desktop.Updates.Model;
using Scena.Desktop.Updates.Prompt;
using Scena.Desktop.Updates.Versions;

namespace Scena.Desktop.Tests.Updates.Coordination;

public sealed class AutoUpdateCoordinatorTests
{
    [Fact]
    public async Task APostponedUpdateIsNeitherDownloadedNorInstalled()
    {
        ForbiddenPackageDownloader downloader = new();
        ForbiddenUpdateInstaller installer = new();
        AutoUpdateCoordinator coordinator = new(
            new InstalledScenaDetector(),
            new NewerReleaseSource(),
            new FixedCurrentVersionProvider(),
            new NumericUpdateVersionPolicy(),
            new PostponingConsentPrompt(),
            downloader,
            installer,
            new SilentDiagnosticLogger(),
            new SilentActivityLogger());

        bool installerStarted = await coordinator.RunAsync();

        Assert.False(installerStarted);
        Assert.False(downloader.WasCalled);
        Assert.False(installer.WasCalled);
    }

    private sealed class InstalledScenaDetector : IInstallationDetector
    {
        public bool IsInstalled => true;
    }

    private sealed class NewerReleaseSource : IUpdateReleaseSource
    {
        public Task<UpdateRelease?> GetLatestAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<UpdateRelease?>(new UpdateRelease(
                new Version(2, 0, 0),
                "v2.0.0",
                new Uri("https://example.test/setup.exe"),
                new Uri("https://example.test/setup.exe.sha256"),
                "Scena-Setup-2.0.0-win-x64.exe"));
    }

    private sealed class FixedCurrentVersionProvider : ICurrentVersionProvider
    {
        public Version Current { get; } = new(1, 0, 0);
    }

    private sealed class PostponingConsentPrompt : IUpdateConsentPrompt
    {
        public Task<bool> RequestAsync(UpdateRelease release) => Task.FromResult(false);
    }

    private sealed class ForbiddenPackageDownloader : IUpdatePackageDownloader
    {
        public bool WasCalled { get; private set; }

        public Task<string> DownloadVerifiedAsync(
            UpdateRelease release,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            return Task.FromResult(string.Empty);
        }
    }

    private sealed class ForbiddenUpdateInstaller : IUpdateInstaller
    {
        public bool WasCalled { get; private set; }

        public void Start(string setupPath) => WasCalled = true;
    }

    private sealed class SilentDiagnosticLogger : IDiagnosticLogger
    {
        public void Info(string message) { }

        public void Warning(string message) { }

        public void Failure(string message, Exception exception) { }
    }

    private sealed class SilentActivityLogger : IActivityLogger
    {
        public void Record(string action, string details) { }
    }
}
