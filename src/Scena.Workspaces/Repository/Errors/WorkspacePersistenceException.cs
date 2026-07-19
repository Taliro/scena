namespace Scena.Workspaces.Repository.Errors;

public sealed class WorkspacePersistenceException : IOException
{
    public WorkspacePersistenceException(string filePath, Exception innerException)
        : base($"The workspace document '{filePath}' could not be read or written.", innerException)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }
}
