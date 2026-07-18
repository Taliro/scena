using Scena.Scenes.Model;

namespace Scena.Layouts.Resolution;

public sealed record ResolvedPlacement(RoleId RoleId, int X, int Y, int Width, int Height, int ZOrder);

