using Scena.Layouts.Model;

namespace Scena.Layouts.Resolution;

public sealed class ProportionalLayoutResolver : ILayoutResolver
{
    public IReadOnlyList<ResolvedPlacement> Resolve(SceneLayout layout, IEnumerable<MonitorWorkArea> monitors)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(monitors);

        Dictionary<MonitorSlot, MonitorWorkArea> workAreas = monitors
            .Select(monitor => monitor.Validate())
            .ToDictionary(monitor => monitor.Slot);

        List<ResolvedPlacement> resolved = [];
        foreach (WindowPlacement placement in layout.Placements.OrderBy(placement => placement.ZOrder))
        {
            if (!workAreas.TryGetValue(placement.Monitor, out MonitorWorkArea monitor))
            {
                continue;
            }

            resolved.Add(new ResolvedPlacement(
                placement.RoleId,
                monitor.X + Scale(placement.Bounds.X, monitor.Width),
                monitor.Y + Scale(placement.Bounds.Y, monitor.Height),
                Scale(placement.Bounds.Width, monitor.Width),
                Scale(placement.Bounds.Height, monitor.Height),
                placement.ZOrder));
        }

        return resolved;
    }

    private static int Scale(double normalizedValue, int pixels) =>
        (int)Math.Round(normalizedValue * pixels, MidpointRounding.AwayFromZero);
}
