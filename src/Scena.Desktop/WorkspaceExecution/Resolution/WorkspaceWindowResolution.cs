using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Model;

namespace Scena.Desktop.WorkspaceExecution.Resolution;

public sealed record WorkspaceWindowResolution
{
    public WorkspaceWindowResolution(
        IEnumerable<WorkspaceWindowAssignment> assignments,
        IEnumerable<WorkspaceRole> unresolvedRoles,
        IReadOnlyList<MonitorSnapshot> monitors)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(unresolvedRoles);
        ArgumentNullException.ThrowIfNull(monitors);

        Assignments = Array.AsReadOnly(assignments.ToArray());
        UnresolvedRoles = Array.AsReadOnly(unresolvedRoles.ToArray());
        Monitors = monitors;
    }

    public IReadOnlyList<WorkspaceWindowAssignment> Assignments { get; }

    public IReadOnlyList<WorkspaceRole> UnresolvedRoles { get; }

    public IReadOnlyList<MonitorSnapshot> Monitors { get; }
}
