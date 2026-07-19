namespace Scena.Desktop.Programs.Capture.Shell;

public interface IShellWindowLocationResolver
{
    string? ResolveDirectory(string windowHandle);
}
