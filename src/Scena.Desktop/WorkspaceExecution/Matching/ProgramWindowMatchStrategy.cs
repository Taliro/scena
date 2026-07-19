using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.WorkspaceExecution.Matching;

public sealed class ProgramWindowMatchStrategy : IWindowMatchStrategy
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
        string? executablePath = NormalizeFullPath(program.ExecutablePath);
        if (executablePath is not null)
        {
            WindowSnapshot[] executableMatches = candidates.Where(window =>
                string.Equals(
                    NormalizeFullPath(window.ExecutablePath),
                    executablePath,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (executableMatches.Length > 0)
            {
                if (program.WindowMatch is null)
                {
                    return executableMatches[0];
                }

                WindowSnapshot? criteriaMatch = executableMatches.FirstOrDefault(window =>
                    MatchesCriteria(program.WindowMatch, window));
                bool canUseObservedWindowFallback =
                    program.Origin == ProgramOrigin.Observed &&
                    program.LaunchKind != ProgramLaunchKind.ShellTarget &&
                    executableMatches.Length == 1;
                return criteriaMatch ?? (canUseObservedWindowFallback ? executableMatches[0] : null);
            }
        }

        return program.WindowMatch is null
            ? null
            : candidates.FirstOrDefault(window => MatchesCriteria(program.WindowMatch, window));
    }

    private static bool MatchesCriteria(WindowMatchCriteria criteria, WindowSnapshot window) =>
        (criteria.WindowClass is null ||
         string.Equals(criteria.WindowClass, window.ClassName, StringComparison.OrdinalIgnoreCase)) &&
        (criteria.TitleContains is null ||
         window.Title.Contains(criteria.TitleContains, StringComparison.OrdinalIgnoreCase));

    private static string? NormalizeFullPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Path.GetFullPath(path.Trim());
        }
        catch (Exception exception) when (
            exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }
}
