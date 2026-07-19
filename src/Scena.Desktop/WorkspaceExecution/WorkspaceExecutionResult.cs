using Scena.Desktop.WorkspaceExecution.Planning;

namespace Scena.Desktop.WorkspaceExecution;

public sealed record WorkspaceExecutionResult
{
    public WorkspaceExecutionResult(
        IEnumerable<WorkspaceMoveTarget> appliedTargets,
        IEnumerable<string> missingRoles)
    {
        ArgumentNullException.ThrowIfNull(appliedTargets);
        ArgumentNullException.ThrowIfNull(missingRoles);

        AppliedTargets = Array.AsReadOnly(appliedTargets.ToArray());
        MissingRoles = Array.AsReadOnly(missingRoles.ToArray());
    }

    public IReadOnlyList<WorkspaceMoveTarget> AppliedTargets { get; }

    public int MovedCount => AppliedTargets.Count;

    public IReadOnlyList<string> MissingRoles { get; }

    public int MissingCount => MissingRoles.Count;
}
