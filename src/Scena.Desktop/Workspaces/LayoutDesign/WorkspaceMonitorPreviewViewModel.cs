using Scena.Desktop.Workspaces.Editing;

namespace Scena.Desktop.Workspaces.LayoutDesign;

public sealed class WorkspaceMonitorPreviewViewModel(
    string monitor,
    string displayName,
    IReadOnlyList<WorkspacePanePreviewViewModel> panes)
{
    public string Monitor { get; } = monitor;

    public string DisplayName { get; } = displayName;

    public IReadOnlyList<WorkspacePanePreviewViewModel> Panes { get; } = panes;

    public bool HasApplications => Panes.Count > 0;
}
