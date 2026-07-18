using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;

namespace Scena.Layouts.Split.Projection;

public sealed class LinearSplitPlacementProjector : ISplitPlacementProjector
{
    public IReadOnlyList<WindowPlacement> Project(AdaptiveSplitLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);

        List<WindowPlacement> placements = new(layout.Panes.Count);
        double cursor = 0;

        for (int index = 0; index < layout.Panes.Count; index++)
        {
            SplitPane pane = layout.Panes[index];
            double extent = index == layout.Panes.Count - 1
                ? 1d - cursor
                : decimal.ToDouble(pane.Extent);

            NormalizedBounds bounds = layout.Orientation == SplitOrientation.Horizontal
                ? new NormalizedBounds(cursor, 0, extent, 1)
                : new NormalizedBounds(0, cursor, 1, extent);

            placements.Add(new WindowPlacement(pane.RoleId, layout.Monitor, bounds, index));
            cursor += extent;
        }

        return placements;
    }
}
