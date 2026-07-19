using Scena.Desktop.Discovery;
using Scena.Desktop.Palette;
using Scena.Desktop.Settings;
using Scena.Desktop.Shell.Execution;
using Scena.Desktop.Shell.Status;
using Scena.Desktop.Workspaces;
using Scena.Desktop.Workspaces.Interaction;

namespace Scena.Desktop.Shell;

public sealed class SceneShellViewModel(
    WorkspaceViewModel workspace,
    ObservedWindowsViewModel discovery,
    CommandPaletteViewModel palette,
    SettingsViewModel settings,
    WorkspaceExecutionViewModel execution,
    ShellStatusViewModel status,
    WorkspaceEditorInteractionViewModel editorInteraction)
{
    private bool _initialized;

    public WorkspaceViewModel Workspace { get; } = workspace;

    public ObservedWindowsViewModel Discovery { get; } = discovery;

    public CommandPaletteViewModel Palette { get; } = palette;

    public SettingsViewModel Settings { get; } = settings;

    public WorkspaceExecutionViewModel Execution { get; } = execution;

    public ShellStatusViewModel Status { get; } = status;

    public WorkspaceEditorInteractionViewModel EditorInteraction { get; } = editorInteraction;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        Settings.Initialize();
        await Task.WhenAll(
            Workspace.InitializeAsync(cancellationToken),
            Discovery.InitializeAsync(cancellationToken));
        _initialized = true;
    }
}
