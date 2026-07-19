namespace Scena.Desktop.Diagnostics.Logging.Writers;

public sealed class DiagnosticLogger(ILogFileWriter writer) : IDiagnosticLogger
{
    public void Info(string message) => writer.Enqueue("diagnostic", "INFO", message);

    public void Warning(string message) => writer.Enqueue("diagnostic", "WARNING", message);

    public void Failure(string message, Exception exception) =>
        writer.Enqueue("diagnostic", "ERROR", message, exception);
}
