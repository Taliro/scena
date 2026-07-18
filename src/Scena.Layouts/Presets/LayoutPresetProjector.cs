using Scena.Layouts.Model;

namespace Scena.Layouts.Presets;

public sealed class LayoutPresetProjector : ILayoutPresetProjector
{
    public IReadOnlyList<NormalizedBounds> Project(
        LayoutPresetKind preset,
        IReadOnlyList<double> weights)
    {
        ArgumentNullException.ThrowIfNull(weights);
        if (weights.Count == 0)
        {
            return [];
        }

        EnsureValidWeights(weights);
        return preset switch
        {
            LayoutPresetKind.Columns => ProjectLinear(weights, horizontal: true),
            LayoutPresetKind.Rows => ProjectLinear(weights, horizontal: false),
            LayoutPresetKind.Grid => ProjectGrid(weights.Count),
            LayoutPresetKind.MainLeft => ProjectMainSide(weights.Count, mainOnLeft: true),
            LayoutPresetKind.MainRight => ProjectMainSide(weights.Count, mainOnLeft: false),
            LayoutPresetKind.MainTop => ProjectMainTop(weights.Count),
            _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, "Unsupported layout preset."),
        };
    }

    private static List<NormalizedBounds> ProjectLinear(
        IReadOnlyList<double> weights,
        bool horizontal)
    {
        double[] extents = NormalizeWithMinimumExtent(weights);
        double cursor = 0D;
        List<NormalizedBounds> bounds = new(weights.Count);
        for (int index = 0; index < weights.Count; index++)
        {
            double end = index == weights.Count - 1
                ? 1D
                : cursor + extents[index];
            double extent = end - cursor;
            bounds.Add(horizontal
                ? new NormalizedBounds(cursor, 0D, extent, 1D)
                : new NormalizedBounds(0D, cursor, 1D, extent));
            cursor = end;
        }

        return bounds;
    }

    private static double[] NormalizeWithMinimumExtent(IReadOnlyList<double> weights)
    {
        double minimumExtent = Math.Min(0.10D, 0.50D / weights.Count);
        bool[] clamped = new bool[weights.Count];

        while (true)
        {
            int clampedCount = clamped.Count(value => value);
            double remainingExtent = 1D - (minimumExtent * clampedCount);
            double activeWeight = weights.Where((_, index) => !clamped[index]).Sum();
            int[] newlyClamped = Enumerable.Range(0, weights.Count)
                .Where(index => !clamped[index] &&
                    (remainingExtent * weights[index] / activeWeight) < minimumExtent)
                .ToArray();
            if (newlyClamped.Length == 0)
            {
                double[] extents = new double[weights.Count];
                int correctionIndex = -1;
                for (int index = 0; index < weights.Count; index++)
                {
                    if (clamped[index])
                    {
                        extents[index] = minimumExtent;
                        continue;
                    }

                    extents[index] = remainingExtent * weights[index] / activeWeight;
                    correctionIndex = index;
                }

                extents[correctionIndex] += 1D - extents.Sum();
                return extents;
            }

            foreach (int index in newlyClamped)
            {
                clamped[index] = true;
            }
        }
    }

    private static List<NormalizedBounds> ProjectGrid(int count)
    {
        if (count == 1)
        {
            return [FullScreen()];
        }

        if (count == 3)
        {
            return
            [
                new NormalizedBounds(0D, 0D, 0.5D, 0.5D),
                new NormalizedBounds(0.5D, 0D, 0.5D, 0.5D),
                new NormalizedBounds(0D, 0.5D, 1D, 0.5D),
            ];
        }

        int columns = (int)Math.Ceiling(Math.Sqrt(count));
        int rows = (int)Math.Ceiling((double)count / columns);
        List<NormalizedBounds> bounds = new(count);
        for (int index = 0; index < count; index++)
        {
            int row = index / columns;
            int column = index % columns;
            int itemsInRow = Math.Min(columns, count - (row * columns));
            double width = 1D / itemsInRow;
            double height = 1D / rows;
            bounds.Add(new NormalizedBounds(column * width, row * height, width, height));
        }

        return bounds;
    }

    private static List<NormalizedBounds> ProjectMainSide(int count, bool mainOnLeft)
    {
        if (count == 1)
        {
            return [FullScreen()];
        }

        const double mainWidth = 0.6D;
        double sideWidth = 1D - mainWidth;
        double mainX = mainOnLeft ? 0D : sideWidth;
        double sideX = mainOnLeft ? mainWidth : 0D;
        List<NormalizedBounds> bounds = [new(mainX, 0D, mainWidth, 1D)];
        double height = 1D / (count - 1);
        for (int index = 1; index < count; index++)
        {
            bounds.Add(new NormalizedBounds(sideX, (index - 1) * height, sideWidth, height));
        }

        return bounds;
    }

    private static List<NormalizedBounds> ProjectMainTop(int count)
    {
        if (count == 1)
        {
            return [FullScreen()];
        }

        const double mainHeight = 0.6D;
        double width = 1D / (count - 1);
        List<NormalizedBounds> bounds = [new(0D, 0D, 1D, mainHeight)];
        for (int index = 1; index < count; index++)
        {
            bounds.Add(new NormalizedBounds((index - 1) * width, mainHeight, width, 1D - mainHeight));
        }

        return bounds;
    }

    private static NormalizedBounds FullScreen() => new(0D, 0D, 1D, 1D);

    private static void EnsureValidWeights(IEnumerable<double> weights)
    {
        if (weights.Any(weight => !double.IsFinite(weight) || weight <= 0D))
        {
            throw new ArgumentOutOfRangeException(nameof(weights), "Layout weights must be finite and positive.");
        }
    }
}
