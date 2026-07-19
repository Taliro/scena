using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.WorkspaceExecution.Planning;

public sealed record WorkspaceMoveTarget(string Handle, WindowBounds Bounds, string RoleName);
