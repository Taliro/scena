namespace Scena.Workspaces.Placement;

public readonly record struct LayoutSlotId
{
    public LayoutSlotId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim().ToLowerInvariant();
    }

    public string Value { get; }

    public override string ToString() => Value;
}
