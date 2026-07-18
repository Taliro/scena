using Scena.Layouts.Split.Model;
using Scena.Layouts.Split.Resizing;

namespace Scena.Desktop.LayoutEditor.Events;

public sealed class SplitLayoutChangedEventArgs(
    AdaptiveSplitLayout previousLayout,
    SplitResizeResult resizeResult,
    int dividerIndex) : EventArgs
{
    public AdaptiveSplitLayout PreviousLayout { get; } =
        previousLayout ?? throw new ArgumentNullException(nameof(previousLayout));

    public AdaptiveSplitLayout Layout { get; } =
        resizeResult?.Layout ?? throw new ArgumentNullException(nameof(resizeResult));

    public int DividerIndex { get; } = dividerIndex;

    public decimal RequestedDelta { get; } = resizeResult.RequestedDelta;

    public decimal AppliedDelta { get; } = resizeResult.AppliedDelta;

    public bool WasClamped { get; } = resizeResult.WasClamped;
}
