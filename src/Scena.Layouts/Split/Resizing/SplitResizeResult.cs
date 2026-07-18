using Scena.Layouts.Split.Model;

namespace Scena.Layouts.Split.Resizing;

public sealed record SplitResizeResult
{
    public SplitResizeResult(AdaptiveSplitLayout layout, decimal requestedDelta, decimal appliedDelta)
    {
        ArgumentNullException.ThrowIfNull(layout);

        Layout = layout;
        RequestedDelta = requestedDelta;
        AppliedDelta = appliedDelta;
    }

    public AdaptiveSplitLayout Layout { get; }

    public decimal RequestedDelta { get; }

    public decimal AppliedDelta { get; }

    public bool WasClamped => RequestedDelta != AppliedDelta;
}
