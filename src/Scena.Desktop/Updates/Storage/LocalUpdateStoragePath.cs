namespace Scena.Desktop.Updates.Storage;

public sealed class LocalUpdateStoragePath : IUpdateStoragePath
{
    public string GetDirectory(Version version) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Scena",
        "Updates",
        version.ToString());
}
