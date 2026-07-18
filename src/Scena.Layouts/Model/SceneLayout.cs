using Scena.Scenes.Model;

namespace Scena.Layouts.Model;

public sealed class SceneLayout
{
    private readonly IReadOnlyList<WindowPlacement> _placements;

    public SceneLayout(SceneId sceneId, IEnumerable<WindowPlacement> placements)
    {
        ArgumentNullException.ThrowIfNull(placements);

        WindowPlacement[] materializedPlacements = placements.ToArray();
        if (materializedPlacements.Select(placement => placement.RoleId).Distinct().Count() != materializedPlacements.Length)
        {
            throw new ArgumentException("A role can only have one placement in a scene layout.", nameof(placements));
        }

        SceneId = sceneId;
        _placements = materializedPlacements;
    }

    public SceneId SceneId { get; }

    public IReadOnlyList<WindowPlacement> Placements => _placements;
}

