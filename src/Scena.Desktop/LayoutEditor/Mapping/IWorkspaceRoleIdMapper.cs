using Scena.Scenes.Model;
using Scena.Workspaces.Identity;

namespace Scena.Desktop.LayoutEditor.Mapping;

public interface IWorkspaceRoleIdMapper
{
    RoleId Map(WorkspaceRoleId workspaceRoleId);
}
