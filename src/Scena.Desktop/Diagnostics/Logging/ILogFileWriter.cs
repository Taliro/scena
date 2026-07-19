namespace Scena.Desktop.Diagnostics.Logging;

public interface ILogFileWriter
{
    void Enqueue(string category, string level, string message, Exception? exception = null);
}
