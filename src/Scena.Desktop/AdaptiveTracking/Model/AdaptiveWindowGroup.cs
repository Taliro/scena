using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.AdaptiveTracking.Model;

public sealed class AdaptiveWindowGroup
{
    private readonly IReadOnlyList<AdaptiveTrackedWindow> _windows;

    public AdaptiveWindowGroup(
        SplitOrientation orientation,
        IEnumerable<AdaptiveTrackedWindow> windows,
        WindowBounds? outerBounds = null)
    {
        ArgumentNullException.ThrowIfNull(windows);
        if (!Enum.IsDefined(orientation))
        {
            throw new ArgumentOutOfRangeException(nameof(orientation));
        }

        AdaptiveTrackedWindow[] ordered = windows.ToArray();
        if (ordered.Length < 2)
        {
            throw new ArgumentException("An adaptive group requires at least two windows.", nameof(windows));
        }

        if (ordered.Select(window => window.Handle).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ordered.Length)
        {
            throw new ArgumentException("A window can only occur once in an adaptive group.", nameof(windows));
        }

        EnsureAxisOrder(orientation, ordered);
        Orientation = orientation;
        _windows = Array.AsReadOnly(ordered);
        OuterBounds = outerBounds ?? FindOuterBounds(ordered);
    }

    public SplitOrientation Orientation { get; }

    public IReadOnlyList<AdaptiveTrackedWindow> Windows => _windows;

    public WindowBounds OuterBounds { get; }

    public AdaptiveWindowGroup WithWindows(IEnumerable<AdaptiveTrackedWindow> windows) =>
        new(Orientation, windows, OuterBounds);

    private static void EnsureAxisOrder(
        SplitOrientation orientation,
        AdaptiveTrackedWindow[] windows)
    {
        for (int index = 1; index < windows.Length; index++)
        {
            int previousStart = AxisStart(orientation, windows[index - 1].Bounds);
            int currentStart = AxisStart(orientation, windows[index].Bounds);
            if (currentStart < previousStart)
            {
                throw new ArgumentException("Adaptive group windows must be ordered on their split axis.", nameof(windows));
            }
        }
    }

    private static int AxisStart(SplitOrientation orientation, WindowBounds bounds) =>
        orientation is SplitOrientation.Horizontal ? bounds.Left : bounds.Top;

    private static WindowBounds FindOuterBounds(IEnumerable<AdaptiveTrackedWindow> windows)
    {
        AdaptiveTrackedWindow[] materialized = windows.ToArray();
        int left = materialized.Min(window => window.Bounds.Left);
        int top = materialized.Min(window => window.Bounds.Top);
        int right = materialized.Max(window => window.Bounds.Left + window.Bounds.Width);
        int bottom = materialized.Max(window => window.Bounds.Top + window.Bounds.Height);
        return new WindowBounds(left, top, right - left, bottom - top);
    }
}
