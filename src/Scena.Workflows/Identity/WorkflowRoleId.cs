namespace Scena.Workflows.Identity;

public readonly record struct WorkflowRoleId
{
    public WorkflowRoleId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("A workflow role identifier cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public Guid Value { get; }

    public static WorkflowRoleId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString("D");
}
