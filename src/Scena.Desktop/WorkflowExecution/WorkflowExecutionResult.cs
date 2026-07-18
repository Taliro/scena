using Scena.Desktop.WorkflowExecution.Planning;

namespace Scena.Desktop.WorkflowExecution;

public sealed record WorkflowExecutionResult
{
    public WorkflowExecutionResult(
        IEnumerable<WorkflowMoveTarget> appliedTargets,
        IEnumerable<string> missingRoles)
    {
        ArgumentNullException.ThrowIfNull(appliedTargets);
        ArgumentNullException.ThrowIfNull(missingRoles);

        AppliedTargets = Array.AsReadOnly(appliedTargets.ToArray());
        MissingRoles = Array.AsReadOnly(missingRoles.ToArray());
    }

    public IReadOnlyList<WorkflowMoveTarget> AppliedTargets { get; }

    public int MovedCount => AppliedTargets.Count;

    public IReadOnlyList<string> MissingRoles { get; }

    public int MissingCount => MissingRoles.Count;
}
