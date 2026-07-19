using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Scena.Desktop.Localization;
using Scena.Desktop.Programs.Selection;
using Scena.Desktop.Shell.Shortcuts;
using Scena.Desktop.Shell.ShortcutRouting;
using Scena.Desktop.Shell.Switcher;
using Scena.Desktop.Shell.Windowing;
using Scena.Desktop.Workspaces.DragDrop;
using Scena.Desktop.Workspaces.Editing.Views;
using Scena.Layouts.Split.Resizing;

namespace Scena.Desktop.Shell;

public sealed partial class MainWindow : Window
{
    private readonly IGlobalShortcutCoordinator _globalShortcuts;
    private readonly IWorkspaceSwitcher _workspaceSwitcher;

    public MainWindow(
        SceneShellViewModel viewModel,
        IMainWindowConfigurator windowConfigurator,
        IShellShortcutMatcher shortcutMatcher,
        IShortcutRecorder shortcutRecorder,
        IExecutablePicker executablePicker,
        IGlobalShortcutCoordinator globalShortcuts,
        IWorkspaceSwitcher workspaceSwitcher,
        ISplitResizeStrategy splitResizeStrategy,
        IWorkspaceDragDropService workspaceDragDropService,
        ITextLocalizer text)
    {
        ViewModel = viewModel;
        _globalShortcuts = globalShortcuts;
        _workspaceSwitcher = workspaceSwitcher;
        InitializeComponent();
        Root.DataContext = ViewModel;
        WorkspaceOverview.Configure(ViewModel);
        WorkspaceOverview.ApplyRequested += OnOverviewApplyRequested;
        WorkspaceOverview.EditRequested += OnOverviewEditRequested;
        WorkspaceOverview.PaletteRequested += OnOverviewPaletteRequested;
        SettingsPanel.Configure(ViewModel);
        WorkspaceEditor.Configure(new WorkspaceEditorViewDependencies(
            ViewModel,
            this,
            shortcutMatcher,
            shortcutRecorder,
            executablePicker,
            globalShortcuts,
            splitResizeStrategy,
            workspaceDragDropService,
            text));
        windowConfigurator.Configure(this, TitleBarDragRegion);
        _globalShortcuts.Attach(this, () => _workspaceSwitcher.ToggleAsync());
        Root.Loaded += OnRootLoaded;
    }

    public SceneShellViewModel ViewModel { get; }

    private async void OnRootLoaded(object sender, RoutedEventArgs args)
    {
        Root.Loaded -= OnRootLoaded;
        await RunGuardedAsync(() => ViewModel.InitializeAsync());
    }

    private async void OnPaletteClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(() => _workspaceSwitcher.ToggleAsync());
    }

    private void OnRootKeyDown(object sender, KeyRoutedEventArgs args)
    {
        WorkspaceEditor.TryHandleKeyDown(args);
    }

    private void OnSettingsClick(object sender, RoutedEventArgs args)
    {
        ViewModel.Palette.Close();
        ViewModel.Settings.Open();
    }

    private async void OnCreateWorkspaceClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(async () =>
        {
            WorkspaceEditor.ResetInteraction();
            ViewModel.Workspace.BeginCreate();
            await ViewModel.Discovery.RefreshAsync();
        });
    }

    private async void OnOverviewEditRequested(object? sender, EventArgs args)
    {
        ViewModel.Palette.Close();
        await RunGuardedAsync(async () =>
        {
            WorkspaceEditor.ResetInteraction();
            ViewModel.Workspace.OpenEditor();
            await ViewModel.Discovery.RefreshAsync();
        });
    }

    private async void OnOverviewApplyRequested(object? sender, EventArgs args)
    {
        await RunGuardedAsync(() => ViewModel.Execution.ApplyAsync(ViewModel.Workspace.ActiveWorkspace));
    }

    private async void OnOverviewPaletteRequested(object? sender, EventArgs args)
    {
        await RunGuardedAsync(() => _workspaceSwitcher.ToggleAsync());
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "This is the top-level WinUI event boundary.")]
    private async Task RunGuardedAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception error)
        {
            ViewModel.Status.Report(error);
        }
    }
}
