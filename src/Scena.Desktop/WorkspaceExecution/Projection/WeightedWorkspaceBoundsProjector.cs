using Scena.AgentControl.Snapshots;
using Scena.Desktop.Workspaces.LayoutPresets;
using Scena.Desktop.WorkspaceExecution.Resolution;
using Scena.Layouts.Model;
using Scena.Layouts.Presets;

namespace Scena.Desktop.WorkspaceExecution.Projection;

public sealed class WeightedWorkspaceBoundsProjector(
    ILayoutPresetProjector presetProjector) : IWorkspaceBoundsProjector
{
    public IReadOnlyList<WindowBounds> Project(
        IReadOnlyList<WorkspaceWindowAssignment> assignments,
        WindowBounds workArea)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        if (assignments.Count == 0)
        {
            return [];
        }

        if (workArea.Width <= 0 || workArea.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workArea), "A monitor work area must be positive.");
        }

        LayoutPresetKind preset = WorkspaceLayoutPreset.Parse(
            assignments[0].Role.Placement.Slot.Value,
            assignments[0].Role.Placement.Orientation);
        IReadOnlyList<NormalizedBounds> normalized = presetProjector.Project(
            preset,
            assignments.Select(assignment => assignment.Role.Placement.Weight).ToArray());
        return normalized.Select(bounds => ToPixels(bounds, workArea)).ToArray();
    }

    private static WindowBounds ToPixels(NormalizedBounds bounds, WindowBounds workArea)
    {
        int left = workArea.Left + Scale(bounds.X, workArea.Width);
        int top = workArea.Top + Scale(bounds.Y, workArea.Height);
        int right = workArea.Left + Scale(bounds.X + bounds.Width, workArea.Width);
        int bottom = workArea.Top + Scale(bounds.Y + bounds.Height, workArea.Height);
        return new WindowBounds(left, top, right - left, bottom - top);
    }

    private static int Scale(double value, int pixels) =>
        (int)Math.Round(value * pixels, MidpointRounding.AwayFromZero);
}
