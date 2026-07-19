using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Desktop.WorkspaceExecution.Planning;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.AdaptiveTracking.Grouping;

public sealed class GeometricAdaptiveWindowGroupStrategy : IAdaptiveWindowGroupStrategy
{
    public IReadOnlyList<AdaptiveWindowGroup> Infer(IReadOnlyList<WorkspaceMoveTarget> appliedTargets)
    {
        ArgumentNullException.ThrowIfNull(appliedTargets);

        AdaptiveTrackedWindow[] windows = appliedTargets
            .GroupBy(target => target.Handle, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Where(target => target.Bounds.Width > 0 && target.Bounds.Height > 0)
            .Select(target => new AdaptiveTrackedWindow(target.Handle, target.Bounds))
            .ToArray();

        List<AdaptiveWindowGroup> candidates = [];
        AddHorizontalCandidates(windows, candidates);
        AddVerticalCandidates(windows, candidates);

        HashSet<string> assignedHandles = new(StringComparer.OrdinalIgnoreCase);
        List<AdaptiveWindowGroup> selected = [];
        foreach (AdaptiveWindowGroup candidate in candidates
                     .OrderByDescending(group => group.Windows.Count)
                     .ThenByDescending(group => (long)group.OuterBounds.Width * group.OuterBounds.Height)
                     .ThenBy(group => group.Orientation))
        {
            if (candidate.Windows.Any(window => assignedHandles.Contains(window.Handle)))
            {
                continue;
            }

            selected.Add(candidate);
            foreach (AdaptiveTrackedWindow window in candidate.Windows)
            {
                assignedHandles.Add(window.Handle);
            }
        }

        return Array.AsReadOnly(selected.ToArray());
    }

    private static void AddHorizontalCandidates(
        IEnumerable<AdaptiveTrackedWindow> windows,
        ICollection<AdaptiveWindowGroup> candidates)
    {
        foreach (IGrouping<(int Top, int Height), AdaptiveTrackedWindow> band in windows
                     .GroupBy(window => (window.Bounds.Top, window.Bounds.Height)))
        {
            AddContiguousRuns(
                band.OrderBy(window => window.Bounds.Left).ToArray(),
                SplitOrientation.Horizontal,
                candidates);
        }
    }

    private static void AddVerticalCandidates(
        IEnumerable<AdaptiveTrackedWindow> windows,
        ICollection<AdaptiveWindowGroup> candidates)
    {
        foreach (IGrouping<(int Left, int Width), AdaptiveTrackedWindow> band in windows
                     .GroupBy(window => (window.Bounds.Left, window.Bounds.Width)))
        {
            AddContiguousRuns(
                band.OrderBy(window => window.Bounds.Top).ToArray(),
                SplitOrientation.Vertical,
                candidates);
        }
    }

    private static void AddContiguousRuns(
        IReadOnlyList<AdaptiveTrackedWindow> ordered,
        SplitOrientation orientation,
        ICollection<AdaptiveWindowGroup> candidates)
    {
        List<AdaptiveTrackedWindow> run = [];
        foreach (AdaptiveTrackedWindow window in ordered)
        {
            if (run.Count > 0 && AxisEnd(orientation, run[^1].Bounds) != AxisStart(orientation, window.Bounds))
            {
                AddRun(run, orientation, candidates);
                run = [];
            }

            run.Add(window);
        }

        AddRun(run, orientation, candidates);
    }

    private static void AddRun(
        List<AdaptiveTrackedWindow> run,
        SplitOrientation orientation,
        ICollection<AdaptiveWindowGroup> candidates)
    {
        if (run.Count >= 2)
        {
            candidates.Add(new AdaptiveWindowGroup(orientation, run));
        }
    }

    private static int AxisStart(SplitOrientation orientation, WindowBounds bounds) =>
        orientation is SplitOrientation.Horizontal ? bounds.Left : bounds.Top;

    private static int AxisEnd(SplitOrientation orientation, WindowBounds bounds) =>
        AxisStart(orientation, bounds) +
        (orientation is SplitOrientation.Horizontal ? bounds.Width : bounds.Height);
}
