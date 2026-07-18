using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace Scena.Desktop.Programs.Icons;

public sealed class WindowsProgramIconProvider : IProgramIconProvider
{
    private const uint ThumbnailSize = 48;
    private readonly Dictionary<string, BitmapImage> _cache = new(StringComparer.OrdinalIgnoreCase);

    public object? GetIcon(string? executablePath)
    {
        string? path = Normalize(executablePath);
        if (path is null)
        {
            return null;
        }

        lock (_cache)
        {
            if (_cache.TryGetValue(path, out BitmapImage? cached))
            {
                return cached;
            }

            BitmapImage icon = new()
            {
                DecodePixelHeight = (int)ThumbnailSize,
                DecodePixelWidth = (int)ThumbnailSize,
            };
            _cache.Add(path, icon);
            _ = PopulateAsync(icon, path);
            return icon;
        }
    }

    private static string? Normalize(string? executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || !Path.IsPathFullyQualified(executablePath))
        {
            return null;
        }

        try
        {
            return Path.GetFullPath(executablePath);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private static async Task PopulateAsync(BitmapImage icon, string executablePath)
    {
        try
        {
            StorageFile file = await StorageFile.GetFileFromPathAsync(executablePath);
            using StorageItemThumbnail thumbnail = await file.GetThumbnailAsync(
                ThumbnailMode.SingleItem,
                ThumbnailSize,
                ThumbnailOptions.UseCurrentScale);
            await icon.SetSourceAsync(thumbnail);
        }
        catch (Exception error) when (error is
            FileNotFoundException or
            UnauthorizedAccessException or
            ArgumentException or
            COMException)
        {
            // L'interface conserve son symbole générique lorsque Windows ne fournit aucune icône.
        }
    }
}
