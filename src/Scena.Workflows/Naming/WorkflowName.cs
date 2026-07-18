namespace Scena.Workflows.Naming;

public sealed record WorkflowName
{
    public WorkflowName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString() => Value;
}
