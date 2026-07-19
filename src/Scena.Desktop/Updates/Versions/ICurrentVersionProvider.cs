namespace Scena.Desktop.Updates.Versions;

public interface ICurrentVersionProvider
{
    Version Current { get; }
}
