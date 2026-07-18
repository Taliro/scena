using Scena.Desktop.AdaptiveTracking.Model;

namespace Scena.Desktop.AdaptiveTracking.Positioning;

public interface IWindowBatchPositioner
{
    void Apply(IReadOnlyList<AdaptiveTrackedWindow> windows);
}
