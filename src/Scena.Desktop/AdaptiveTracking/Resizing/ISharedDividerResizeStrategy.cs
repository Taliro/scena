using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Model;

namespace Scena.Desktop.AdaptiveTracking.Resizing;

public interface ISharedDividerResizeStrategy
{
    AdaptiveResizePlan? Resize(
        AdaptiveWindowGroup group,
        string changedHandle,
        WindowBounds observedBounds);
}
