using Scena.Layouts.Split.Model;

namespace Scena.Layouts.Split.Resizing;

public interface ISplitResizeStrategy
{
    SplitResizeResult Resize(AdaptiveSplitLayout layout, int dividerIndex, decimal requestedDelta);
}
