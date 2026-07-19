using Scena.AgentControl.Snapshots;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.Programs.Capture.Shell;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.WorkspaceExecution.Matching;

public sealed class FileExplorerWindowMatchStrategy(
    IShellWindowLocationResolver locationResolver,
    IDiagnosticLogger? diagnosticLogger = null) : IStatefulWindowMatchStrategy
{
    private const string ExplorerExecutable = "explorer.exe";
    private readonly IDiagnosticLogger _log = diagnosticLogger ?? NullDiagnosticLogger.Instance;

    public bool CanHandle(ProgramReference program) =>
        program.LaunchKind == ProgramLaunchKind.ShellTarget &&
        string.Equals(
            Path.GetFileName(program.ExecutablePath),
            ExplorerExecutable,
            StringComparison.OrdinalIgnoreCase);

    public WindowSnapshot? FindMatch(
        ProgramReference program,
        IEnumerable<WindowSnapshot> windows,
        IReadOnlySet<string> excludedHandles)
    {
        string expectedDirectory = NormalizeDirectory(program.LaunchTarget);
        WindowSnapshot[] candidates = windows
            .Where(window => IsCandidate(program, window, excludedHandles))
            .OrderByDescending(window => window.IsVisible)
            .ToArray();
        foreach (WindowSnapshot window in candidates)
        {
            string? observedDirectory = locationResolver.ResolveDirectory(window.Handle);
            if (observedDirectory is not null && string.Equals(
                    NormalizeDirectory(observedDirectory),
                    expectedDirectory,
                    StringComparison.OrdinalIgnoreCase))
            {
                _log.Info(
                    $"Explorer directory matched. Handle={window.Handle}; " +
                    $"directory=\"{observedDirectory}\"; visible={window.IsVisible}.");
                return window;
            }
        }

        _log.Info(
            $"No Explorer directory matched. Expected=\"{expectedDirectory}\"; " +
            $"eligibleCandidates={candidates.Length}.");
        return null;
    }

    private static bool IsCandidate(
        ProgramReference program,
        WindowSnapshot window,
        IReadOnlySet<string> excludedHandles) =>
        !excludedHandles.Contains(window.Handle) &&
        string.Equals(
            Path.GetFileName(window.ExecutablePath),
            ExplorerExecutable,
            StringComparison.OrdinalIgnoreCase) &&
        (string.IsNullOrWhiteSpace(program.WindowMatch?.WindowClass) ||
         string.Equals(
             window.ClassName,
             program.WindowMatch.WindowClass,
             StringComparison.OrdinalIgnoreCase));

    private static string NormalizeDirectory(string directory) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
}
