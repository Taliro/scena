using Scena.Desktop.Workspaces.Editing;
using Scena.Layouts.Presets;

namespace Scena.Desktop.Workspaces.LayoutDesign;

public sealed class WorkspaceMonitorPreviewViewModel(
    string monitor,
    string displayName,
    LayoutPresetKind organization,
    IReadOnlyList<WorkspacePanePreviewViewModel> panes,
    Action<LayoutPresetKind> applyOrganization)
{
    public string Monitor { get; } = monitor;

    public string DisplayName { get; } = displayName;

    public LayoutPresetKind Organization { get; } = organization;

    public IReadOnlyList<WorkspacePanePreviewViewModel> Panes { get; } = panes;

    public bool HasApplications => Panes.Count > 0;

    public void ApplyOrganization(LayoutPresetKind organization) => applyOrganization(organization);
}
