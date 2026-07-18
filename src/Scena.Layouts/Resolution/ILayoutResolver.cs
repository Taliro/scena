using Scena.Layouts.Model;

namespace Scena.Layouts.Resolution;

public interface ILayoutResolver
{
    IReadOnlyList<ResolvedPlacement> Resolve(SceneLayout layout, IEnumerable<MonitorWorkArea> monitors);
}

