using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkflowExecution.Projection;
using Scena.Desktop.WorkflowExecution.Resolution;
using Scena.Layouts.Presets;
using Scena.Workflows.Identity;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;
using Scena.Workflows.Programs;

namespace Scena.Desktop.Tests.WorkflowExecution;

public sealed class WeightedWorkflowBoundsProjectorTests
{
    [Fact]
    public void HorizontalProjectionIsWeightedContiguousAndPixelExact()
    {
        WorkflowWindowAssignment[] assignments =
        [
            Assignment("One", 1, SplitOrientation.Horizontal),
            Assignment("Two", 2, SplitOrientation.Horizontal),
            Assignment("Three", 1, SplitOrientation.Horizontal),
        ];

        IReadOnlyList<WindowBounds> bounds = new WeightedWorkflowBoundsProjector(new LayoutPresetProjector()).Project(
            assignments,
            new WindowBounds(100, 20, 1000, 700));

        Assert.Equal(new WindowBounds(100, 20, 250, 700), bounds[0]);
        Assert.Equal(new WindowBounds(350, 20, 500, 700), bounds[1]);
        Assert.Equal(new WindowBounds(850, 20, 250, 700), bounds[2]);
    }

    [Fact]
    public void VerticalProjectionUsesTheCompleteWorkArea()
    {
        WorkflowWindowAssignment[] assignments =
        [
            Assignment("Top", 1, SplitOrientation.Vertical),
            Assignment("Bottom", 3, SplitOrientation.Vertical),
        ];

        IReadOnlyList<WindowBounds> bounds = new WeightedWorkflowBoundsProjector(new LayoutPresetProjector()).Project(
            assignments,
            new WindowBounds(-10, 40, 800, 1000));

        Assert.Equal(new WindowBounds(-10, 40, 800, 250), bounds[0]);
        Assert.Equal(new WindowBounds(-10, 290, 800, 750), bounds[1]);
    }

    [Fact]
    public void ProjectionUsesTheSameMinimumConstrainedRatiosAsTheLayoutPreview()
    {
        WorkflowWindowAssignment[] assignments =
        [
            Assignment("Tiny", 0.01, SplitOrientation.Horizontal),
            Assignment("Small", 0.09, SplitOrientation.Horizontal),
            Assignment("Large", 0.90, SplitOrientation.Horizontal),
        ];

        IReadOnlyList<WindowBounds> bounds = new WeightedWorkflowBoundsProjector(new LayoutPresetProjector()).Project(
            assignments,
            new WindowBounds(0, 0, 1000, 500));

        Assert.Equal(new WindowBounds(0, 0, 100, 500), bounds[0]);
        Assert.Equal(new WindowBounds(100, 0, 100, 500), bounds[1]);
        Assert.Equal(new WindowBounds(200, 0, 800, 500), bounds[2]);
    }

    private static WorkflowWindowAssignment Assignment(
        string name,
        double weight,
        SplitOrientation orientation)
    {
        WorkflowRole role = new(
            WorkflowRoleId.New(),
            new WorkflowRoleName(name),
            new ProgramReference(new ProgramId($"program-{name}"), name, $@"C:\{name}.exe", ProgramOrigin.Installed),
            new PlacementPreference(MonitorTarget.Primary, new LayoutSlotId("main"), 0, orientation, weight));
        WindowSnapshot window = new(
            $"handle-{name}",
            1,
            role.Program.ExecutablePath!,
            name,
            "Class",
            new WindowBounds(0, 0, 1, 1),
            true);
        return new WorkflowWindowAssignment(role, window);
    }
}
