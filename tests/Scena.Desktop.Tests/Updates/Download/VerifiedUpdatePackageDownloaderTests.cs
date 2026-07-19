using System.Net;
using System.Security.Cryptography;
using System.Text;
using Scena.Desktop.Updates.Download;
using Scena.Desktop.Updates.Model;
using Scena.Desktop.Updates.Storage;

namespace Scena.Desktop.Tests.Updates.Download;

public sealed class VerifiedUpdatePackageDownloaderTests
{
    [Fact]
    public async Task StoresASetupWhoseChecksumMatches()
    {
        byte[] setup = Encoding.UTF8.GetBytes("verified setup");
        string checksum = Convert.ToHexStringLower(SHA256.HashData(setup));
        using HttpClient client = new(new ReleaseAssetHandler(setup, checksum));
        TestUpdateStoragePath storage = new();
        VerifiedUpdatePackageDownloader downloader = new(client, storage);

        string path = await downloader.DownloadVerifiedAsync(CreateRelease());

        Assert.Equal(setup, await File.ReadAllBytesAsync(path));
        Directory.Delete(storage.DirectoryPath, true);
    }

    [Fact]
    public async Task RejectsASetupWhoseChecksumDoesNotMatch()
    {
        using HttpClient client = new(new ReleaseAssetHandler(
            Encoding.UTF8.GetBytes("modified setup"),
            new string('0', 64)));
        TestUpdateStoragePath storage = new();
        VerifiedUpdatePackageDownloader downloader = new(client, storage);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            downloader.DownloadVerifiedAsync(CreateRelease()));
        Directory.Delete(storage.DirectoryPath, true);
    }

    private static UpdateRelease CreateRelease() => new(
        new Version(99, 0, 0),
        "v99.0.0",
        new Uri("https://example.test/setup.exe"),
        new Uri("https://example.test/setup.exe.sha256"),
        $"Scena-Setup-test-{Guid.NewGuid():N}.exe");

    private sealed class ReleaseAssetHandler(byte[] setup, string checksum) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            HttpContent content = request.RequestUri!.AbsolutePath.EndsWith(".sha256", StringComparison.Ordinal)
                ? new StringContent($"{checksum}  setup.exe", Encoding.ASCII)
                : new ByteArrayContent(setup);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }

    private sealed class TestUpdateStoragePath : IUpdateStoragePath
    {
        public string DirectoryPath { get; } = Path.Combine(
            Environment.CurrentDirectory,
            "UpdateTests",
            Guid.NewGuid().ToString("N"));

        public string GetDirectory(Version version) => DirectoryPath;
    }
}
