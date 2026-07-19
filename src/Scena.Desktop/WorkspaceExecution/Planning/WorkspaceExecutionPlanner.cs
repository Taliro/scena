using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkspaceExecution.Monitors;
using Scena.Desktop.WorkspaceExecution.Projection;
using Scena.Desktop.WorkspaceExecution.Resolution;
using Scena.Workspaces.Model;
using Scena.Workspaces.Identity;

namespace Scena.Desktop.WorkspaceExecution.Planning;

public sealed class WorkspaceExecutionPlanner(
    IWorkspaceMonitorResolutionStrategy monitorResolutionStrategy,
    IWorkspaceBoundsProjector boundsProjector) : IWorkspaceExecutionPlanner
{
    public WorkspaceExecutionPlan Create(WorkspaceWindowResolution resolution)
    {
        ArgumentNullException.ThrowIfNull(resolution);

        List<WorkspaceMoveTarget> targets = [];
        List<string> missingRoles = resolution.UnresolvedRoles
            .Select(role => role.Name.Value)
            .ToList();

        IReadOnlyDictionary<WorkspaceRoleId, MonitorSnapshot> resolvedMonitors =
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
            WorkspaceWindowAssignment[] orderedAssignments = monitorGroup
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
                WorkspaceRole role = orderedAssignments[index].Role;
                targets.Add(new WorkspaceMoveTarget(
                    orderedAssignments[index].Window.Handle,
                    bounds[index],
                    role.Name.Value));
            }
        }

        return new WorkspaceExecutionPlan(targets, missingRoles);
    }
}
