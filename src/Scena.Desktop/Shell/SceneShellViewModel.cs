using Scena.Desktop.Discovery;
using Scena.Desktop.Palette;
using Scena.Desktop.Settings;
using Scena.Desktop.Shell.Execution;
using Scena.Desktop.Shell.Status;
using Scena.Desktop.Workspace;
using Scena.Desktop.Workspace.Interaction;

namespace Scena.Desktop.Shell;

public sealed class SceneShellViewModel(
    WorkflowWorkspaceViewModel workspace,
    ObservedWindowsViewModel discovery,
    CommandPaletteViewModel palette,
    SettingsViewModel settings,
    WorkflowExecutionViewModel execution,
    ShellStatusViewModel status,
    WorkflowEditorInteractionViewModel editorInteraction)
{
    private bool _initialized;

    public WorkflowWorkspaceViewModel Workspace { get; } = workspace;

    public ObservedWindowsViewModel Discovery { get; } = discovery;

    public CommandPaletteViewModel Palette { get; } = palette;

    public SettingsViewModel Settings { get; } = settings;

    public WorkflowExecutionViewModel Execution { get; } = execution;

    public ShellStatusViewModel Status { get; } = status;

    public WorkflowEditorInteractionViewModel EditorInteraction { get; } = editorInteraction;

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
