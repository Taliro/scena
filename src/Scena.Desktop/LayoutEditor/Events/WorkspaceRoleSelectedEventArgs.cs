using Scena.Desktop.Workspaces.Editing;

namespace Scena.Desktop.LayoutEditor.Events;

public sealed class WorkspaceRoleSelectedEventArgs(WorkspaceRoleEditorViewModel role) : EventArgs
{
    public WorkspaceRoleEditorViewModel Role { get; } = role;
}
