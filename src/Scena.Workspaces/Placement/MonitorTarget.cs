namespace Scena.Workspaces.Placement;

public readonly record struct MonitorTarget
{
    public MonitorTarget(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim().ToLowerInvariant();
    }

    public string Value { get; }

    public static MonitorTarget Primary => new("primary");

    public override string ToString() => Value;
}
