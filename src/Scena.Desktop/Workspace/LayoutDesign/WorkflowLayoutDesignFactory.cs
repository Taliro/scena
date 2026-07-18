using Scena.Desktop.Discovery.Monitors;
using Scena.Desktop.Workspace.Editing;
using Scena.Layouts.Presets;

namespace Scena.Desktop.Workspace.LayoutDesign;

public sealed class WorkflowLayoutDesignFactory(
    IObservedMonitorSource monitorSource,
    ILayoutPresetProjector presetProjector) : IWorkflowLayoutDesignFactory
{
    public WorkflowLayoutDesignViewModel Create(WorkflowEditorViewModel editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return new WorkflowLayoutDesignViewModel(editor, monitorSource, presetProjector);
    }
}
