namespace Scena.Desktop.Diagnostics.Logging.Writers;

public sealed class ActivityLogger(ILogFileWriter writer) : IActivityLogger
{
    public void Record(string action, string details)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        writer.Enqueue("activity", "ACTION", $"{action} | {details}");
    }
}
