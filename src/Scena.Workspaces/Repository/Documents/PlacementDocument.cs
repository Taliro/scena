using Scena.Workspaces.Placement;

namespace Scena.Workspaces.Repository.Documents;

internal sealed record PlacementDocument(
    string Monitor,
    string Slot,
    int Order,
    SplitOrientation Orientation,
    double Weight);
