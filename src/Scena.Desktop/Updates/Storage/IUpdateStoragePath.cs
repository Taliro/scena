namespace Scena.Desktop.Updates.Storage;

public interface IUpdateStoragePath
{
    string GetDirectory(Version version);
}
