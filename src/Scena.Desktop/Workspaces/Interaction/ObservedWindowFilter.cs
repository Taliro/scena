using Scena.Desktop.Discovery;

namespace Scena.Desktop.Workspaces.Interaction;

public sealed class ObservedWindowFilter : IObservedWindowFilter
{
    public IReadOnlyList<ObservedWindowViewModel> Filter(
        IEnumerable<ObservedWindowViewModel> windows,
        string query)
    {
        ArgumentNullException.ThrowIfNull(windows);
        string normalizedQuery = query?.Trim() ?? string.Empty;

        return windows
            .Where(window => Matches(window, normalizedQuery))
            .OrderBy(window => window.ProcessName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(window => window.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }

    private static bool Matches(ObservedWindowViewModel window, string query) =>
        query.Length == 0 ||
        window.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
        window.ProcessName.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
        window.Subtitle.Contains(query, StringComparison.CurrentCultureIgnoreCase);
}
