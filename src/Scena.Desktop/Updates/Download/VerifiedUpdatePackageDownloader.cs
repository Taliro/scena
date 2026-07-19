using System.Security.Cryptography;
using Scena.Desktop.Updates.Model;
using Scena.Desktop.Updates.Storage;

namespace Scena.Desktop.Updates.Download;

public sealed class VerifiedUpdatePackageDownloader(
    HttpClient httpClient,
    IUpdateStoragePath storagePath) : IUpdatePackageDownloader
{
    public async Task<string> DownloadVerifiedAsync(
        UpdateRelease release,
        CancellationToken cancellationToken = default)
    {
        string updateDirectory = storagePath.GetDirectory(release.Version);
        Directory.CreateDirectory(updateDirectory);

        string setupPath = Path.Combine(updateDirectory, Path.GetFileName(release.SetupFileName));
        string temporaryPath = $"{setupPath}.download";
        string checksumText = await httpClient.GetStringAsync(release.ChecksumUri, cancellationToken);
        string expectedHash = ParseChecksum(checksumText);

        try
        {
            using HttpResponseMessage response = await httpClient.GetAsync(
                release.SetupUri,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            await using Stream source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using (FileStream destination = new(
                temporaryPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                await source.CopyToAsync(destination, cancellationToken);
                await destination.FlushAsync(cancellationToken);
            }

            string actualHash = await ComputeSha256Async(temporaryPath, cancellationToken);
            if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("The downloaded Scena setup failed SHA-256 verification.");
            }

            File.Move(temporaryPath, setupPath, true);
            return setupPath;
        }
        catch
        {
            File.Delete(temporaryPath);
            throw;
        }
    }

    private static string ParseChecksum(string value)
    {
        string checksum = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
            ?? string.Empty;
        if (checksum.Length != 64 || checksum.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new InvalidDataException("The Scena release contains an invalid SHA-256 checksum.");
        }

        return checksum;
    }

    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using FileStream stream = new(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexStringLower(hash);
    }
}
