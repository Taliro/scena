namespace Scena.Workspaces.Placement;

public sealed record PlacementPreference
{
    public PlacementPreference(
        MonitorTarget monitor,
        LayoutSlotId slot,
        int order,
        SplitOrientation orientation = SplitOrientation.Horizontal,
        double weight = 1D)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        if (!double.IsFinite(weight) || weight <= 0D)
        {
            throw new ArgumentOutOfRangeException(nameof(weight), weight, "A placement weight must be finite and positive.");
        }

        Monitor = monitor;
        Slot = slot;
        Order = order;
        Orientation = orientation;
        Weight = weight;
    }

    public MonitorTarget Monitor { get; }

    public LayoutSlotId Slot { get; }

    public int Order { get; }

    public SplitOrientation Orientation { get; }

    public double Weight { get; }
}
