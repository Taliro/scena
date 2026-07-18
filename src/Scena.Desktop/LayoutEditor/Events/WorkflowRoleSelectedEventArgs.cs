using Scena.Desktop.Workspace.Editing;

namespace Scena.Desktop.LayoutEditor.Events;

public sealed class WorkflowRoleSelectedEventArgs(WorkflowRoleEditorViewModel role) : EventArgs
{
    public WorkflowRoleEditorViewModel Role { get; } = role;
}
