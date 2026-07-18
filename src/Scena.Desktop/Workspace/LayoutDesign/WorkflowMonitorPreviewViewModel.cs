using Scena.Desktop.Workspace.Editing;

namespace Scena.Desktop.Workspace.LayoutDesign;

public sealed class WorkflowMonitorPreviewViewModel(
    string monitor,
    string displayName,
    IReadOnlyList<WorkspacePanePreviewViewModel> panes)
{
    public string Monitor { get; } = monitor;

    public string DisplayName { get; } = displayName;

    public IReadOnlyList<WorkspacePanePreviewViewModel> Panes { get; } = panes;

    public bool HasApplications => Panes.Count > 0;
}
