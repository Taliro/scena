using Scena.Layouts.Model;

namespace Scena.Layouts.Presets;

public interface ILayoutPresetProjector
{
    IReadOnlyList<NormalizedBounds> Project(
        LayoutPresetKind preset,
        IReadOnlyList<double> weights);
}
