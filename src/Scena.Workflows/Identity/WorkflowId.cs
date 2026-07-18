namespace Scena.Workflows.Identity;

public readonly record struct WorkflowId
{
    public WorkflowId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("A workflow identifier cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public Guid Value { get; }

    public static WorkflowId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString("D");
}
