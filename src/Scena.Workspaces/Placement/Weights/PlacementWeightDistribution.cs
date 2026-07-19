namespace Scena.Workspaces.Placement.Weights;

public sealed class PlacementWeightDistribution
{
    private const decimal PreferredMinimumExtent = 0.10m;
    private const decimal MaximumReservedMinimumExtent = 0.50m;

    private readonly IReadOnlyList<decimal> _extents;

    private PlacementWeightDistribution(decimal minimumExtent, decimal[] extents)
    {
        MinimumExtent = minimumExtent;
        _extents = Array.AsReadOnly(extents);
    }

    public decimal MinimumExtent { get; }

    public IReadOnlyList<decimal> Extents => _extents;

    public static PlacementWeightDistribution Create(IEnumerable<double> weights)
    {
        ArgumentNullException.ThrowIfNull(weights);

        double[] materializedWeights = weights.ToArray();
        if (materializedWeights.Length == 0)
        {
            throw new ArgumentException("A placement distribution requires at least one weight.", nameof(weights));
        }

        if (materializedWeights.Any(weight => !double.IsFinite(weight) || weight <= 0D))
        {
            throw new ArgumentOutOfRangeException(nameof(weights), "Placement weights must be finite and positive.");
        }

        decimal minimumExtent = Math.Min(
            PreferredMinimumExtent,
            MaximumReservedMinimumExtent / materializedWeights.Length);
        decimal[] scaledWeights = ScaleWithoutOverflow(materializedWeights);
        decimal[] extents = DistributeWithMinimum(scaledWeights, minimumExtent);
        return new PlacementWeightDistribution(minimumExtent, extents);
    }

    private static decimal[] ScaleWithoutOverflow(double[] weights)
    {
        try
        {
            decimal[] convertedWeights = weights.Select(Convert.ToDecimal).ToArray();
            if (convertedWeights.All(weight => weight > 0m))
            {
                return convertedWeights;
            }
        }
        catch (OverflowException)
        {
            // Extremely large finite doubles are scaled below before decimal conversion.
        }

        double maximumWeight = weights.Max();
        decimal[] scaledWeights = new decimal[weights.Length];
        for (int index = 0; index < weights.Length; index++)
        {
            scaledWeights[index] = Convert.ToDecimal(weights[index] / maximumWeight);
        }

        return scaledWeights;
    }

    private static decimal[] DistributeWithMinimum(
        decimal[] scaledWeights,
        decimal minimumExtent)
    {
        bool[] clamped = new bool[scaledWeights.Length];

        while (true)
        {
            int clampedCount = clamped.Count(isClamped => isClamped);
            decimal remainingExtent = 1m - minimumExtent * clampedCount;
            decimal activeWeight = scaledWeights
                .Where((_, index) => !clamped[index])
                .Sum();
            int[] newlyClamped = Enumerable.Range(0, scaledWeights.Length)
                .Where(index => !clamped[index] &&
                    remainingExtent * scaledWeights[index] / activeWeight < minimumExtent)
                .ToArray();

            if (newlyClamped.Length == 0)
            {
                return AllocateExtents(scaledWeights, clamped, minimumExtent, remainingExtent, activeWeight);
            }

            foreach (int index in newlyClamped)
            {
                clamped[index] = true;
            }
        }
    }

    private static decimal[] AllocateExtents(
        decimal[] scaledWeights,
        bool[] clamped,
        decimal minimumExtent,
        decimal remainingExtent,
        decimal activeWeight)
    {
        decimal[] extents = new decimal[scaledWeights.Length];
        int correctionIndex = -1;

        for (int index = 0; index < extents.Length; index++)
        {
            if (clamped[index])
            {
                extents[index] = minimumExtent;
                continue;
            }

            extents[index] = remainingExtent * scaledWeights[index] / activeWeight;
            correctionIndex = index;
        }

        extents[correctionIndex] += 1m - extents.Sum();
        return extents;
    }
}
