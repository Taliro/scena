using Scena.Desktop.Discovery.Monitors;
using Scena.Desktop.Workspaces.Editing;
using Scena.Layouts.Presets;

namespace Scena.Desktop.Workspaces.LayoutDesign;

public sealed class WorkspaceLayoutDesignFactory(
    IObservedMonitorSource monitorSource,
    ILayoutPresetProjector presetProjector) : IWorkspaceLayoutDesignFactory
{
    public WorkspaceLayoutDesignViewModel Create(WorkspaceEditorViewModel editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return new WorkspaceLayoutDesignViewModel(editor, monitorSource, presetProjector);
    }
}
