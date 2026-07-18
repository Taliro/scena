namespace Scena.Desktop.AdaptiveTracking.Model;

public sealed record AdaptiveResizePlan
{
    public AdaptiveResizePlan(
        AdaptiveWindowGroup group,
        IEnumerable<AdaptiveTrackedWindow> windowsToMove)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(windowsToMove);

        AdaptiveTrackedWindow[] materialized = windowsToMove.ToArray();
        if (materialized.Length == 0)
        {
            throw new ArgumentException("A resize plan must move at least one window.", nameof(windowsToMove));
        }

        Group = group;
        WindowsToMove = Array.AsReadOnly(materialized);
    }

    public AdaptiveWindowGroup Group { get; }

    public IReadOnlyList<AdaptiveTrackedWindow> WindowsToMove { get; }
}
