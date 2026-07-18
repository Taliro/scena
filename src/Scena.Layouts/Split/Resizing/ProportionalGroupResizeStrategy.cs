using Scena.Layouts.Split.Model;

namespace Scena.Layouts.Split.Resizing;

public sealed class ProportionalGroupResizeStrategy : ISplitResizeStrategy
{
    public SplitResizeResult Resize(AdaptiveSplitLayout layout, int dividerIndex, decimal requestedDelta)
    {
        SplitResizeGuard.Validate(layout, dividerIndex);

        int[] leadingIndices = Enumerable.Range(0, dividerIndex + 1).ToArray();
        int[] trailingIndices = Enumerable.Range(dividerIndex + 1, layout.Panes.Count - dividerIndex - 1).ToArray();
        decimal minimumDelta = -GetShrinkCapacity(layout.Panes, leadingIndices);
        decimal maximumDelta = GetShrinkCapacity(layout.Panes, trailingIndices);
        decimal appliedDelta = Math.Clamp(requestedDelta, minimumDelta, maximumDelta);

        if (appliedDelta == 0m)
        {
            return new SplitResizeResult(layout, requestedDelta, appliedDelta);
        }

        SplitPane[] resizedPanes = layout.Panes.ToArray();
        if (appliedDelta > 0m)
        {
            Grow(resizedPanes, leadingIndices, appliedDelta);
            Shrink(resizedPanes, trailingIndices, appliedDelta);
        }
        else
        {
            decimal magnitude = -appliedDelta;
            Shrink(resizedPanes, leadingIndices, magnitude);
            Grow(resizedPanes, trailingIndices, magnitude);
        }

        CorrectNormalizedTotal(resizedPanes, appliedDelta > 0m ? leadingIndices : trailingIndices);

        AdaptiveSplitLayout resizedLayout = new(layout.Monitor, layout.Orientation, resizedPanes);
        return new SplitResizeResult(resizedLayout, requestedDelta, appliedDelta);
    }

    private static decimal GetShrinkCapacity(IReadOnlyList<SplitPane> panes, int[] indices) =>
        indices.Sum(index => panes[index].Extent - panes[index].MinimumExtent);

    private static void Grow(SplitPane[] panes, int[] indices, decimal amount)
    {
        decimal totalWeight = indices.Sum(index => panes[index].Extent);
        decimal remaining = amount;

        for (int position = 0; position < indices.Length; position++)
        {
            int index = indices[position];
            decimal growth = position == indices.Length - 1
                ? remaining
                : amount * panes[index].Extent / totalWeight;

            panes[index] = panes[index].WithExtent(panes[index].Extent + growth);
            remaining -= growth;
        }
    }

    private static void Shrink(SplitPane[] panes, int[] indices, decimal amount)
    {
        decimal totalCapacity = GetShrinkCapacity(panes, indices);
        decimal remaining = amount;

        for (int position = 0; position < indices.Length; position++)
        {
            int index = indices[position];
            decimal capacity = panes[index].Extent - panes[index].MinimumExtent;
            decimal shrinkage = position == indices.Length - 1
                ? Math.Min(capacity, remaining)
                : Math.Min(capacity, amount * capacity / totalCapacity);

            panes[index] = panes[index].WithExtent(panes[index].Extent - shrinkage);
            remaining -= shrinkage;
        }

        if (remaining != 0m)
        {
            DistributeShrinkRemainder(panes, indices, remaining);
        }
    }

    private static void DistributeShrinkRemainder(SplitPane[] panes, int[] indices, decimal remaining)
    {
        foreach (int index in indices)
        {
            decimal capacity = panes[index].Extent - panes[index].MinimumExtent;
            decimal shrinkage = Math.Min(capacity, remaining);
            panes[index] = panes[index].WithExtent(panes[index].Extent - shrinkage);
            remaining -= shrinkage;

            if (remaining == 0m)
            {
                return;
            }
        }

        throw new InvalidOperationException("The requested split shrinkage exceeds the available pane capacity.");
    }

    private static void CorrectNormalizedTotal(SplitPane[] panes, int[] growingIndices)
    {
        decimal correction = 1m - panes.Sum(pane => pane.Extent);
        if (correction == 0m)
        {
            return;
        }

        int index = growingIndices[^1];
        panes[index] = panes[index].WithExtent(panes[index].Extent + correction);
    }
}
