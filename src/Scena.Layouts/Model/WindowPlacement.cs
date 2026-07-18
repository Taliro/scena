using Scena.Scenes.Model;

namespace Scena.Layouts.Model;

public sealed record WindowPlacement(
    RoleId RoleId,
    MonitorSlot Monitor,
    NormalizedBounds Bounds,
    int ZOrder = 0);

