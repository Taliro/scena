using System.Threading.Channels;

namespace Scena.Desktop.Diagnostics.Logging.Files;

public sealed class QueuedLogFileWriter : ILogFileWriter, IDisposable
{
    private const int MaximumQueuedEntries = 2048;
    private static readonly TimeSpan Retention = TimeSpan.FromDays(14);
    private readonly string _directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Scena",
        "logs");
    private readonly Channel<LogEntry> _entries = Channel.CreateBounded<LogEntry>(
        new BoundedChannelOptions(MaximumQueuedEntries)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false,
        });
    private readonly Task _writerTask;
    private bool _disposed;

    public QueuedLogFileWriter()
    {
        DeleteExpiredLogs();
        _writerTask = Task.Run(WriteEntriesAsync);
    }

    public void Enqueue(string category, string level, string message, Exception? exception = null)
    {
        if (_disposed)
        {
            return;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(level);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        _entries.Writer.TryWrite(new LogEntry(
            DateTimeOffset.Now,
            category,
            level,
            Sanitize(message),
            exception));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _entries.Writer.TryComplete();
        try
        {
            _writerTask.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // Logging must never prevent the application from shutting down.
        }

        GC.SuppressFinalize(this);
    }

    private async Task WriteEntriesAsync()
    {
        try
        {
            Directory.CreateDirectory(_directory);
            await foreach (LogEntry entry in _entries.Reader.ReadAllAsync())
            {
                string path = Path.Combine(
                    _directory,
                    $"{entry.Category}-{entry.Timestamp:yyyy-MM-dd}.log");
                string exception = entry.Exception is null
                    ? string.Empty
                    : $"{Environment.NewLine}{entry.Exception}";
                string line = $"[{entry.Timestamp:O}] {entry.Level,-7} | {entry.Message}{exception}{Environment.NewLine}";
                await File.AppendAllTextAsync(path, line).ConfigureAwait(false);
            }
        }
        catch (Exception)
        {
            // Diagnostics are best effort and must not replace the original failure.
        }
    }

    private void DeleteExpiredLogs()
    {
        try
        {
            if (!Directory.Exists(_directory))
            {
                return;
            }

            DateTime threshold = DateTime.UtcNow.Subtract(Retention);
            foreach (string file in Directory.EnumerateFiles(_directory, "*.log"))
            {
                if (File.GetLastWriteTimeUtc(file) < threshold)
                {
                    File.Delete(file);
                }
            }
        }
        catch (Exception)
        {
            // Retention cleanup is best effort.
        }
    }

    private static string Sanitize(string message) =>
        message.Replace('\r', ' ').Replace('\n', ' ');

    private sealed record LogEntry(
        DateTimeOffset Timestamp,
        string Category,
        string Level,
        string Message,
        Exception? Exception);
}
