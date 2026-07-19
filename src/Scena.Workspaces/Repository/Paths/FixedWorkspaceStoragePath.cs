namespace Scena.Workspaces.Repository.Paths;

public sealed class FixedWorkspaceStoragePath : IWorkspaceStoragePath
{
    public FixedWorkspaceStoragePath(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }
}
