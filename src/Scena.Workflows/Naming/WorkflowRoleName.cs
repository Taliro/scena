namespace Scena.Workflows.Naming;

public sealed record WorkflowRoleName
{
    public WorkflowRoleName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString() => Value;
}
