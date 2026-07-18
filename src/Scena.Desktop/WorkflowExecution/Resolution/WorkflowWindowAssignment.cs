using Scena.AgentControl.Snapshots;
using Scena.Workflows.Model;

namespace Scena.Desktop.WorkflowExecution.Resolution;

public sealed record WorkflowWindowAssignment(WorkflowRole Role, WindowSnapshot Window);
