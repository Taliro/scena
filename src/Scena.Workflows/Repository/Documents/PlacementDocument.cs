using Scena.Workflows.Placement;

namespace Scena.Workflows.Repository.Documents;

internal sealed record PlacementDocument(
    string Monitor,
    string Slot,
    int Order,
    SplitOrientation Orientation,
    double Weight);
