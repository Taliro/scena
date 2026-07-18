using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.WorkflowExecution.Planning;

public sealed record WorkflowMoveTarget(string Handle, WindowBounds Bounds, string RoleName);
