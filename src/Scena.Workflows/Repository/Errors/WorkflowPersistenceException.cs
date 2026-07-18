namespace Scena.Workflows.Repository.Errors;

public sealed class WorkflowPersistenceException : IOException
{
    public WorkflowPersistenceException(string filePath, Exception innerException)
        : base($"The workflow document '{filePath}' could not be read or written.", innerException)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }
}
