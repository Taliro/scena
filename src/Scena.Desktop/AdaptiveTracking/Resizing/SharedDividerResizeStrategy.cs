using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.AdaptiveTracking.Resizing;

public sealed class SharedDividerResizeStrategy : ISharedDividerResizeStrategy
{
    private readonly int _minimumPaneExtent;
    private readonly int _movementTolerance;

    public SharedDividerResizeStrategy(int minimumPaneExtent = 160, int movementTolerance = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumPaneExtent);
        ArgumentOutOfRangeException.ThrowIfNegative(movementTolerance);
        _minimumPaneExtent = minimumPaneExtent;
        _movementTolerance = movementTolerance;
    }

    public AdaptiveResizePlan? Resize(
        AdaptiveWindowGroup group,
        string changedHandle,
        WindowBounds observedBounds)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentException.ThrowIfNullOrWhiteSpace(changedHandle);
        int index = FindWindow(group.Windows, changedHandle);
        if (index < 0)
        {
            return null;
        }

        AdaptiveTrackedWindow changed = group.Windows[index];
        if (changed.Bounds == observedBounds)
        {
            return null;
        }

        int beforeDelta = AxisStart(group.Orientation, observedBounds) -
                          AxisStart(group.Orientation, changed.Bounds);
        int afterDelta = AxisEnd(group.Orientation, observedBounds) -
                         AxisEnd(group.Orientation, changed.Bounds);
        bool beforeChanged = Math.Abs(beforeDelta) > _movementTolerance;
        bool afterChanged = Math.Abs(afterDelta) > _movementTolerance;

        if (beforeChanged && afterChanged &&
            Math.Sign(beforeDelta) == Math.Sign(afterDelta) &&
            Math.Abs(beforeDelta - afterDelta) <= _movementTolerance)
        {
            return RestoreChangedWindow(group, changed);
        }

        bool canResizeBefore = beforeChanged && index > 0;
        bool canResizeAfter = afterChanged && index < group.Windows.Count - 1;
        if (canResizeBefore && canResizeAfter)
        {
            if (Math.Abs(beforeDelta) == Math.Abs(afterDelta))
            {
                return RestoreChangedWindow(group, changed);
            }

            canResizeBefore = Math.Abs(beforeDelta) > Math.Abs(afterDelta);
            canResizeAfter = !canResizeBefore;
        }

        if (canResizeBefore)
        {
            return ResizeDivider(
                group,
                index - 1,
                AxisStart(group.Orientation, observedBounds));
        }

        if (canResizeAfter)
        {
            return ResizeDivider(
                group,
                index,
                AxisEnd(group.Orientation, observedBounds));
        }

        return RestoreChangedWindow(group, changed);
    }

    private AdaptiveResizePlan ResizeDivider(
        AdaptiveWindowGroup group,
        int leadingIndex,
        int requestedDivider)
    {
        AdaptiveTrackedWindow leading = group.Windows[leadingIndex];
        AdaptiveTrackedWindow trailing = group.Windows[leadingIndex + 1];
        int pairStart = AxisStart(group.Orientation, leading.Bounds);
        int pairEnd = AxisEnd(group.Orientation, trailing.Bounds);
        int pairExtent = pairEnd - pairStart;
        int effectiveMinimum = Math.Min(_minimumPaneExtent, pairExtent / 2);
        int divider = Math.Clamp(
            requestedDivider,
            pairStart + effectiveMinimum,
            pairEnd - effectiveMinimum);

        AdaptiveTrackedWindow resizedLeading = leading.WithBounds(
            WithAxis(group.Orientation, leading.Bounds, pairStart, divider));
        AdaptiveTrackedWindow resizedTrailing = trailing.WithBounds(
            WithAxis(group.Orientation, trailing.Bounds, divider, pairEnd));
        AdaptiveTrackedWindow[] resizedGroup = group.Windows.ToArray();
        resizedGroup[leadingIndex] = resizedLeading;
        resizedGroup[leadingIndex + 1] = resizedTrailing;

        return new AdaptiveResizePlan(
            group.WithWindows(resizedGroup),
            [resizedLeading, resizedTrailing]);
    }

    private static AdaptiveResizePlan RestoreChangedWindow(
        AdaptiveWindowGroup group,
        AdaptiveTrackedWindow changed) => new(group, [changed]);

    private static int FindWindow(
        IReadOnlyList<AdaptiveTrackedWindow> windows,
        string handle)
    {
        for (int index = 0; index < windows.Count; index++)
        {
            if (string.Equals(windows[index].Handle, handle, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static int AxisStart(SplitOrientation orientation, WindowBounds bounds) =>
        orientation is SplitOrientation.Horizontal ? bounds.Left : bounds.Top;

    private static int AxisEnd(SplitOrientation orientation, WindowBounds bounds) =>
        AxisStart(orientation, bounds) +
        (orientation is SplitOrientation.Horizontal ? bounds.Width : bounds.Height);

    private static WindowBounds WithAxis(
        SplitOrientation orientation,
        WindowBounds original,
        int start,
        int end) => orientation is SplitOrientation.Horizontal
            ? new WindowBounds(start, original.Top, end - start, original.Height)
            : new WindowBounds(original.Left, start, original.Width, end - start);
}
