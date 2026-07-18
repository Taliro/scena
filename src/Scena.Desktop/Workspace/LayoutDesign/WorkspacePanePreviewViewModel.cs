using Scena.Desktop.Workspace.Editing;
using Scena.Layouts.Model;

namespace Scena.Desktop.Workspace.LayoutDesign;

public sealed record WorkspacePanePreviewViewModel(
    WorkflowRoleEditorViewModel Role,
    NormalizedBounds Bounds);
