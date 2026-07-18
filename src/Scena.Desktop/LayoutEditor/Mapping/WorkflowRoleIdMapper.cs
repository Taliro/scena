using Scena.Scenes.Model;
using Scena.Workflows.Identity;

namespace Scena.Desktop.LayoutEditor.Mapping;

public sealed class WorkflowRoleIdMapper : IWorkflowRoleIdMapper
{
    public RoleId Map(WorkflowRoleId workflowRoleId)
    {
        if (workflowRoleId.Value == Guid.Empty)
        {
            throw new ArgumentException("A workflow role identifier cannot be empty.", nameof(workflowRoleId));
        }

        return new RoleId($"workflow-role/{workflowRoleId.Value:D}");
    }
}
