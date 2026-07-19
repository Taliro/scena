using Scena.AgentControl.Snapshots;
using Scena.Workspaces.Model;

namespace Scena.Desktop.WorkspaceExecution.Resolution;

public sealed record WorkspaceWindowAssignment(WorkspaceRole Role, WindowSnapshot Window);
