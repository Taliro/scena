namespace Scena.Workspaces.Identity;

public readonly record struct WorkspaceId
{
    public WorkspaceId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("A workspace identifier cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public Guid Value { get; }

    public static WorkspaceId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString("D");
}
