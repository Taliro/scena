using Scena.Scenes.Model;

namespace Scena.Layouts.Split.Model;

public sealed record SplitPane
{
    public const decimal DefaultMinimumExtent = 0.10m;

    public SplitPane(
        RoleId roleId,
        decimal extent,
        decimal minimumExtent = DefaultMinimumExtent)
    {
        if (string.IsNullOrWhiteSpace(roleId.Value))
        {
            throw new ArgumentException("A split pane requires a valid role identifier.", nameof(roleId));
        }

        if (extent is <= 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(extent), "A pane extent must be greater than zero and at most one.");
        }

        if (minimumExtent is <= 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumExtent),
                "A pane minimum extent must be greater than zero and at most one.");
        }

        if (extent < minimumExtent)
        {
            throw new ArgumentOutOfRangeException(nameof(extent), "A pane extent cannot be smaller than its minimum extent.");
        }

        RoleId = roleId;
        Extent = extent;
        MinimumExtent = minimumExtent;
    }

    public RoleId RoleId { get; }

    public decimal Extent { get; }

    public decimal MinimumExtent { get; }

    public SplitPane WithExtent(decimal extent) => new(RoleId, extent, MinimumExtent);
}
