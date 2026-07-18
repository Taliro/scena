using Scena.Desktop.LayoutEditor.ViewModels;
using Scena.Workflows.Model;
using Scena.Workflows.Placement;

namespace Scena.Desktop.LayoutEditor.Creation;

public interface IWorkflowSplitMonitorFactory
{
    SplitMonitorViewModel Create(Workflow workflow, MonitorTarget monitor, LayoutSlotId slot);
}
