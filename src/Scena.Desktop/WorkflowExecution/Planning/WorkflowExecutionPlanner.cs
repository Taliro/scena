using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkflowExecution.Monitors;
using Scena.Desktop.WorkflowExecution.Projection;
using Scena.Desktop.WorkflowExecution.Resolution;
using Scena.Workflows.Model;
using Scena.Workflows.Identity;

namespace Scena.Desktop.WorkflowExecution.Planning;

public sealed class WorkflowExecutionPlanner(
    IWorkspaceMonitorResolutionStrategy monitorResolutionStrategy,
    IWorkflowBoundsProjector boundsProjector) : IWorkflowExecutionPlanner
{
    public WorkflowExecutionPlan Create(WorkflowWindowResolution resolution)
    {
        ArgumentNullException.ThrowIfNull(resolution);

        List<WorkflowMoveTarget> targets = [];
        List<string> missingRoles = resolution.UnresolvedRoles
            .Select(role => role.Name.Value)
            .ToList();

        IReadOnlyDictionary<WorkflowRoleId, MonitorSnapshot> resolvedMonitors =
            monitorResolutionStrategy.Resolve(resolution.Assignments, resolution.Monitors);
        var resolvedAssignments = resolution.Assignments
            .Select(assignment => new
            {
                Assignment = assignment,
                Monitor = resolvedMonitors.GetValueOrDefault(assignment.Role.Id),
            })
            .ToArray();

        missingRoles.AddRange(resolvedAssignments
            .Where(item => item.Monitor is null)
            .Select(item => item.Assignment.Role.Name.Value));

        foreach (var monitorGroup in resolvedAssignments
                     .Where(item => item.Monitor is not null)
                     .GroupBy(item => item.Monitor!.Id, StringComparer.OrdinalIgnoreCase))
        {
            WorkflowWindowAssignment[] orderedAssignments = monitorGroup
                .Select(item => item.Assignment)
                .OrderBy(assignment => assignment.Role.Placement.Order)
                .ThenBy(assignment => assignment.Role.Placement.Monitor.Value, StringComparer.OrdinalIgnoreCase)
                .ThenBy(assignment => assignment.Role.Placement.Slot.Value, StringComparer.OrdinalIgnoreCase)
                .ThenBy(assignment => assignment.Role.Name.Value, StringComparer.OrdinalIgnoreCase)
                .ThenBy(assignment => assignment.Role.Id.Value)
                .ToArray();
            MonitorSnapshot monitor = monitorGroup.First().Monitor!;

            IReadOnlyList<WindowBounds> bounds = boundsProjector.Project(
                orderedAssignments,
                monitor.WorkArea);
            for (int index = 0; index < orderedAssignments.Length; index++)
            {
                WorkflowRole role = orderedAssignments[index].Role;
                targets.Add(new WorkflowMoveTarget(
                    orderedAssignments[index].Window.Handle,
                    bounds[index],
                    role.Name.Value));
            }
        }

        return new WorkflowExecutionPlan(targets, missingRoles);
    }
}
