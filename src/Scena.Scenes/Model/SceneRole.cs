namespace Scena.Scenes.Model;

public sealed record SceneRole
{
    public SceneRole(RoleId id, string displayName, RoleKind kind, bool isIntervention = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        Id = id;
        DisplayName = displayName.Trim();
        Kind = kind;
        IsIntervention = isIntervention;
    }

    public RoleId Id { get; }

    public string DisplayName { get; }

    public RoleKind Kind { get; }

    public bool IsIntervention { get; }
}

