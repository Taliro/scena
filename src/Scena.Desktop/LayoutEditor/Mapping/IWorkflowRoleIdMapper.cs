using Scena.Scenes.Model;
using Scena.Workflows.Identity;

namespace Scena.Desktop.LayoutEditor.Mapping;

public interface IWorkflowRoleIdMapper
{
    RoleId Map(WorkflowRoleId workflowRoleId);
}
