namespace Scena.Scenes.Model;

public sealed class Scene
{
    private readonly IReadOnlyList<SceneRole> _roles;

    public Scene(SceneId id, string name, IEnumerable<SceneRole> roles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(roles);

        SceneRole[] materializedRoles = roles.ToArray();
        EnsureRoleIdentifiersAreUnique(materializedRoles);

        Id = id;
        Name = name.Trim();
        _roles = materializedRoles;
    }

    public SceneId Id { get; }

    public string Name { get; }

    public IReadOnlyList<SceneRole> Roles => _roles;

    private static void EnsureRoleIdentifiersAreUnique(IEnumerable<SceneRole> roles)
    {
        HashSet<RoleId> identifiers = [];

        foreach (SceneRole role in roles)
        {
            if (!identifiers.Add(role.Id))
            {
                throw new ArgumentException($"The role '{role.Id}' occurs more than once.", nameof(roles));
            }
        }
    }
}

