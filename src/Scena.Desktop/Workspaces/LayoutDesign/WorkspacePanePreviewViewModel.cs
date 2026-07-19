using Scena.Desktop.Workspaces.Editing;
using Scena.Layouts.Model;

namespace Scena.Desktop.Workspaces.LayoutDesign;

public sealed record WorkspacePanePreviewViewModel(
    WorkspaceRoleEditorViewModel Role,
    NormalizedBounds Bounds);
