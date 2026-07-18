namespace Scena.Workflows.Repository.Paths;

public sealed class FixedWorkflowStoragePath : IWorkflowStoragePath
{
    public FixedWorkflowStoragePath(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        FilePath = Path.GetFullPath(filePath);
    }

    public string FilePath { get; }
}
