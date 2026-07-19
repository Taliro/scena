namespace Scena.Desktop.WorkspaceExecution.Planning;

public sealed record WorkspaceExecutionPlan
{
    public WorkspaceExecutionPlan(
        IEnumerable<WorkspaceMoveTarget> targets,
        IEnumerable<string> missingRoles)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(missingRoles);

        Targets = Array.AsReadOnly(targets.ToArray());
        MissingRoles = Array.AsReadOnly(missingRoles.ToArray());
    }

    public IReadOnlyList<WorkspaceMoveTarget> Targets { get; }

    public IReadOnlyList<string> MissingRoles { get; }
}
