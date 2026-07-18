namespace Scena.Desktop.Programs.Icons;

public interface IProgramIconProvider
{
    object? GetIcon(string? executablePath);
}
