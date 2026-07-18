namespace Scena.Desktop.WorkflowExecution.Planning;

public sealed record WorkflowExecutionPlan
{
    public WorkflowExecutionPlan(
        IEnumerable<WorkflowMoveTarget> targets,
        IEnumerable<string> missingRoles)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(missingRoles);

        Targets = Array.AsReadOnly(targets.ToArray());
        MissingRoles = Array.AsReadOnly(missingRoles.ToArray());
    }

    public IReadOnlyList<WorkflowMoveTarget> Targets { get; }

    public IReadOnlyList<string> MissingRoles { get; }
}
