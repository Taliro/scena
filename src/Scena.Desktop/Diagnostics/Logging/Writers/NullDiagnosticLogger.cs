namespace Scena.Desktop.Diagnostics.Logging.Writers;

public sealed class NullDiagnosticLogger : IDiagnosticLogger
{
    public static NullDiagnosticLogger Instance { get; } = new();

    private NullDiagnosticLogger()
    {
    }

    public void Info(string message)
    {
    }

    public void Warning(string message)
    {
    }

    public void Failure(string message, Exception exception)
    {
    }
}
