using System.Diagnostics.CodeAnalysis;

namespace Scena.Desktop.Diagnostics;

public sealed class CrashReporter
{
    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Scena",
        "crash.log");

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Crash reporting must never replace the original failure.")]
    public void Report(string context, Exception error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        ArgumentNullException.ThrowIfNull(error);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.AppendAllText(
                _filePath,
                $"[{DateTimeOffset.Now:O}] {context}{Environment.NewLine}{error}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // Preserve the original exception when diagnostics cannot be written.
        }
    }
}
