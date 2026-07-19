namespace Scena.Workspaces.Identity;

public readonly record struct WorkspaceRoleId
{
    public WorkspaceRoleId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("A workspace role identifier cannot be empty.", nameof(value));
        }

        Value = value;
    }

    public Guid Value { get; }

    public static WorkspaceRoleId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString("D");
}
