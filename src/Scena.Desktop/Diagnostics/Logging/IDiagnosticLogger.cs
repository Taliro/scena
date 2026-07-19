namespace Scena.Desktop.Diagnostics.Logging;

public interface IDiagnosticLogger
{
    void Info(string message);

    void Warning(string message);

    void Failure(string message, Exception exception);
}
