namespace Scena.Workspaces.Naming;

public sealed record WorkspaceRoleName
{
    public WorkspaceRoleName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public string Value { get; }

    public override string ToString() => Value;
}
