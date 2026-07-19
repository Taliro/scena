using Microsoft.UI.Xaml;
using Scena.Desktop.Localization;
using Scena.Desktop.Programs.Selection;
using Scena.Desktop.Shell;
using Scena.Desktop.Shell.Shortcuts;
using Scena.Desktop.Shell.ShortcutRouting;
using Scena.Desktop.Workspaces.DragDrop;
using Scena.Layouts.Split.Resizing;

namespace Scena.Desktop.Workspaces.Editing.Views;

public sealed record WorkspaceEditorViewDependencies(
    SceneShellViewModel ViewModel,
    Window Owner,
    IShellShortcutMatcher ShortcutMatcher,
    IShortcutRecorder ShortcutRecorder,
    IExecutablePicker ExecutablePicker,
    IGlobalShortcutCoordinator GlobalShortcuts,
    ISplitResizeStrategy SplitResizeStrategy,
    IWorkspaceDragDropService WorkspaceDragDropService,
    ITextLocalizer Text);
