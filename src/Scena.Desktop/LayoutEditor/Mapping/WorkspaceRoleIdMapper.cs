using Scena.Scenes.Model;
using Scena.Workspaces.Identity;

namespace Scena.Desktop.LayoutEditor.Mapping;

public sealed class WorkspaceRoleIdMapper : IWorkspaceRoleIdMapper
{
    public RoleId Map(WorkspaceRoleId workspaceRoleId)
    {
        if (workspaceRoleId.Value == Guid.Empty)
        {
            throw new ArgumentException("A workspace role identifier cannot be empty.", nameof(workspaceRoleId));
        }

        return new RoleId($"workspace-role/{workspaceRoleId.Value:D}");
    }
}
