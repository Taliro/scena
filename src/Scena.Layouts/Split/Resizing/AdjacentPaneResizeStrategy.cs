using Scena.Layouts.Split.Model;

namespace Scena.Layouts.Split.Resizing;

public sealed class AdjacentPaneResizeStrategy : ISplitResizeStrategy
{
    public SplitResizeResult Resize(AdaptiveSplitLayout layout, int dividerIndex, decimal requestedDelta)
    {
        SplitResizeGuard.Validate(layout, dividerIndex);

        SplitPane leadingPane = layout.Panes[dividerIndex];
        SplitPane trailingPane = layout.Panes[dividerIndex + 1];
        decimal minimumDelta = leadingPane.MinimumExtent - leadingPane.Extent;
        decimal maximumDelta = trailingPane.Extent - trailingPane.MinimumExtent;
        decimal appliedDelta = Math.Clamp(requestedDelta, minimumDelta, maximumDelta);

        if (appliedDelta == 0m)
        {
            return new SplitResizeResult(layout, requestedDelta, appliedDelta);
        }

        SplitPane[] resizedPanes = layout.Panes.ToArray();
        decimal combinedExtent = leadingPane.Extent + trailingPane.Extent;
        decimal leadingExtent = leadingPane.Extent + appliedDelta;
        resizedPanes[dividerIndex] = leadingPane.WithExtent(leadingExtent);
        resizedPanes[dividerIndex + 1] = trailingPane.WithExtent(combinedExtent - leadingExtent);

        AdaptiveSplitLayout resizedLayout = new(layout.Monitor, layout.Orientation, resizedPanes);
        return new SplitResizeResult(resizedLayout, requestedDelta, appliedDelta);
    }
}
