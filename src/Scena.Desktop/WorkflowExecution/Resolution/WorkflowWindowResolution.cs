using Scena.AgentControl.Snapshots;
using Scena.Workflows.Model;

namespace Scena.Desktop.WorkflowExecution.Resolution;

public sealed record WorkflowWindowResolution
{
    public WorkflowWindowResolution(
        IEnumerable<WorkflowWindowAssignment> assignments,
        IEnumerable<WorkflowRole> unresolvedRoles,
        IReadOnlyList<MonitorSnapshot> monitors)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(unresolvedRoles);
        ArgumentNullException.ThrowIfNull(monitors);

        Assignments = Array.AsReadOnly(assignments.ToArray());
        UnresolvedRoles = Array.AsReadOnly(unresolvedRoles.ToArray());
        Monitors = monitors;
    }

    public IReadOnlyList<WorkflowWindowAssignment> Assignments { get; }

    public IReadOnlyList<WorkflowRole> UnresolvedRoles { get; }

    public IReadOnlyList<MonitorSnapshot> Monitors { get; }
}
