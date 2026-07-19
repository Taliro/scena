using System.Text.Json.Serialization;

namespace Scena.Desktop.Updates.Discovery;

internal sealed class GitHubReleaseResponse
{
    [JsonPropertyName("tag_name")]
    public string TagName { get; init; } = string.Empty;

    [JsonPropertyName("assets")]
    public IReadOnlyList<GitHubReleaseAssetResponse> Assets { get; init; } = [];
}

internal sealed class GitHubReleaseAssetResponse
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("browser_download_url")]
    public Uri? DownloadUri { get; init; }
}
