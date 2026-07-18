using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;

namespace Scena.Layouts.Split.Projection;

public interface ISplitPlacementProjector
{
    IReadOnlyList<WindowPlacement> Project(AdaptiveSplitLayout layout);
}
