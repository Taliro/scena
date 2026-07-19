using Scena.AgentControl.Snapshots;
using Scena.Desktop.Programs.Capture.Shell;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Programs.Capture.Strategies;

public sealed class FileExplorerProgramCaptureStrategy(
    IShellWindowLocationResolver locationResolver) : IObservedProgramCaptureStrategy
{
    private const string ExplorerExecutable = "explorer.exe";

    public ObservedProgramCapture? TryCapture(WindowSnapshot window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!string.Equals(
                Path.GetFileName(window.ExecutablePath),
                ExplorerExecutable,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string? directory = locationResolver.ResolveDirectory(window.Handle);
        return string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)
            ? null
            : new ObservedProgramCapture(
                directory,
                ProgramLaunchKind.ShellTarget,
                CompositeObservedProgramCapture.CreateWindowMatch(window));
    }
}
