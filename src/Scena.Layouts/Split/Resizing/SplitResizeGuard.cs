using Scena.Layouts.Split.Model;

namespace Scena.Layouts.Split.Resizing;

internal static class SplitResizeGuard
{
    public static void Validate(AdaptiveSplitLayout layout, int dividerIndex)
    {
        ArgumentNullException.ThrowIfNull(layout);

        if (dividerIndex < 0 || dividerIndex >= layout.Panes.Count - 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dividerIndex),
                "The divider index must identify a boundary between two panes.");
        }
    }
}
