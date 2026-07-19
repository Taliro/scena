using Scena.Desktop.LayoutEditor.ViewModels;
using Scena.Workspaces.Model;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.LayoutEditor.Creation;

public interface IWorkspaceSplitMonitorFactory
{
    SplitMonitorViewModel Create(Workspace workspace, MonitorTarget monitor, LayoutSlotId slot);
}
