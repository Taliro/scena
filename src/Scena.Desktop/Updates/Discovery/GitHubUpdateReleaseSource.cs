using System.Net;
using System.Net.Http.Json;
using Scena.Desktop.Updates.Model;

namespace Scena.Desktop.Updates.Discovery;

public sealed class GitHubUpdateReleaseSource(HttpClient httpClient) : IUpdateReleaseSource
{
    private static readonly Uri LatestReleaseUri = new(
        "https://api.github.com/repos/Taliro/scena/releases/latest");

    public async Task<UpdateRelease?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.GetAsync(
            LatestReleaseUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        GitHubReleaseResponse release = await response.Content.ReadFromJsonAsync<GitHubReleaseResponse>(
            cancellationToken: cancellationToken) ?? throw new InvalidDataException(
            "GitHub returned an empty release response.");

        string versionText = release.TagName.Trim().TrimStart('v', 'V');
        if (!Version.TryParse(versionText, out Version? version))
        {
            throw new InvalidDataException($"The GitHub release tag '{release.TagName}' is not a numeric version.");
        }

        string setupName = $"Scena-Setup-{versionText}-win-x64.exe";
        GitHubReleaseAssetResponse? setup = release.Assets.FirstOrDefault(asset =>
            string.Equals(asset.Name, setupName, StringComparison.OrdinalIgnoreCase));
        GitHubReleaseAssetResponse? checksum = release.Assets.FirstOrDefault(asset =>
            string.Equals(asset.Name, $"{setupName}.sha256", StringComparison.OrdinalIgnoreCase));

        if (setup?.DownloadUri is null || checksum?.DownloadUri is null)
        {
            throw new InvalidDataException(
                $"Release '{release.TagName}' does not contain the setup and SHA-256 assets expected by Scena.");
        }

        return new UpdateRelease(version, release.TagName, setup.DownloadUri, checksum.DownloadUri, setupName);
    }
}
