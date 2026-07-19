using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkspaceExecution.Matching;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Interventions.Runtime.Matching;

public sealed class InterventionWindowMatchStrategy(
    IWindowMatchStrategy preciseMatcher) : IInterventionWindowMatchStrategy
{
    public WindowSnapshot? FindMatch(
        ProgramReference program,
        IEnumerable<WindowSnapshot> windows,
        IReadOnlySet<string> excludedHandles)
    {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(excludedHandles);

        WindowSnapshot[] candidates = windows
            .Where(window => !excludedHandles.Contains(window.Handle))
            .ToArray();
        WindowSnapshot? preciseMatch = preciseMatcher.FindMatch(program, candidates, excludedHandles);
        if (preciseMatch is not null || string.IsNullOrWhiteSpace(program.ExecutablePath))
        {
            return preciseMatch;
        }

        return candidates.FirstOrDefault(window =>
            !string.IsNullOrWhiteSpace(window.ExecutablePath) &&
            IsSameExecutable(program.ExecutablePath, window.ExecutablePath));
    }

    private static bool IsSameExecutable(string expectedPath, string observedPath)
    {
        string expected = Path.GetFullPath(expectedPath);
        string observed = Path.GetFullPath(observedPath);
        if (string.Equals(expected, observed, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(
                   Path.GetFileName(expected),
                   Path.GetFileName(observed),
                   StringComparison.OrdinalIgnoreCase) &&
               string.Equals(
                   GetSquirrelProductRoot(expected),
                   GetSquirrelProductRoot(observed),
                   StringComparison.OrdinalIgnoreCase);
    }

    private static string? GetSquirrelProductRoot(string executablePath)
    {
        DirectoryInfo? versionDirectory = new FileInfo(executablePath).Directory;
        return versionDirectory?.Parent is not null &&
               versionDirectory.Name.StartsWith("app-", StringComparison.OrdinalIgnoreCase)
            ? versionDirectory.Parent.FullName
            : null;
    }
}
