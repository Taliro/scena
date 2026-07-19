using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Scena.Desktop.Discovery;
using Scena.Desktop.LayoutEditor.Controls;
using Scena.Desktop.LayoutEditor.Events;
using Scena.Desktop.Localization;
using Scena.Desktop.Programs.Selection;
using Scena.Desktop.Shell.Shortcuts;
using Scena.Desktop.Shell.ShortcutRouting;
using Scena.Desktop.Shell.Switcher;
using Scena.Desktop.Shell.Windowing;
using Scena.Desktop.Workspaces;
using Scena.Desktop.Workspaces.DragDrop;
using Scena.Desktop.Workspaces.Editing;
using Scena.Layouts.Presets;
using Scena.Layouts.Split.Resizing;

namespace Scena.Desktop.Shell;

public sealed partial class MainWindow : Window
{
    private readonly IShellShortcutMatcher _shortcutMatcher;
    private readonly IShortcutRecorder _shortcutRecorder;
    private readonly IExecutablePicker _executablePicker;
    private readonly IGlobalShortcutCoordinator _globalShortcuts;
    private readonly IWorkspaceSwitcher _workspaceSwitcher;
    private readonly ISplitResizeStrategy _splitResizeStrategy;
    private readonly IWorkspaceDragDropService _workspaceDragDropService;
    private readonly ITextLocalizer _text;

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
        _shortcutMatcher = shortcutMatcher;
        _shortcutRecorder = shortcutRecorder;
        _executablePicker = executablePicker;
        _globalShortcuts = globalShortcuts;
        _workspaceSwitcher = workspaceSwitcher;
        _splitResizeStrategy = splitResizeStrategy;
        _workspaceDragDropService = workspaceDragDropService;
        _text = text;
        InitializeComponent();
        Root.DataContext = ViewModel;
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
        if (ViewModel.EditorInteraction.IsShortcutRecorderOpen)
        {
            if (_shortcutMatcher.IsDismiss(args))
            {
                ViewModel.EditorInteraction.CloseShortcutRecorder();
                _globalShortcuts.Reactivate();
            }
            else if (_shortcutRecorder.TryCapture(args, out string shortcut))
            {
                ViewModel.EditorInteraction.ApplyRecordedShortcut(shortcut);
                _globalShortcuts.Reactivate();
            }

            args.Handled = true;
            return;
        }

        if (_shortcutMatcher.IsDismiss(args) && ViewModel.EditorInteraction.IsApplicationPickerOpen)
        {
            ViewModel.EditorInteraction.CloseApplicationPicker();
            args.Handled = true;
            return;
        }

        if (_shortcutMatcher.IsDismiss(args) && ViewModel.EditorInteraction.IsMonitorPickerOpen)
        {
            ViewModel.EditorInteraction.CloseMonitorPicker();
            args.Handled = true;
        }
    }

    private void OnSettingsClick(object sender, RoutedEventArgs args)
    {
        ViewModel.Palette.Close();
        ViewModel.Settings.Open();
    }

    private void OnSettingsBackdropTapped(object sender, TappedRoutedEventArgs args)
    {
        ViewModel.Settings.Close();
    }

    private void OnSettingsCloseClick(object sender, RoutedEventArgs args)
    {
        ViewModel.Settings.Close();
    }

    private async void OnCreateWorkspaceClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(async () =>
        {
            ResetEditorInteraction();
            ViewModel.Workspace.BeginCreate();
            await ViewModel.Discovery.RefreshAsync();
        });
    }

    private void OnAdaptiveSplitEditorLoaded(object sender, RoutedEventArgs args)
    {
        ((AdaptiveSplitEditor)sender).ResizeStrategy = _splitResizeStrategy;
    }

    private async void OnEditWorkspaceClick(object sender, RoutedEventArgs args)
    {
        ViewModel.Palette.Close();
        await RunGuardedAsync(async () =>
        {
            ResetEditorInteraction();
            ViewModel.Workspace.OpenEditor();
            await ViewModel.Discovery.RefreshAsync();
        });
    }

    private async void OnApplyWorkspaceClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(() => ViewModel.Execution.ApplyAsync(ViewModel.Workspace.ActiveWorkspace));
    }

    private void OnRoleMoveUpClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel role })
        {
            ViewModel.Workspace.Editor.Move(role, -1);
        }
    }

    private void OnRoleMoveDownClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel role })
        {
            ViewModel.Workspace.Editor.Move(role, 1);
        }
    }

    private void OnRoleRemoveClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel role })
        {
            ViewModel.Workspace.Editor.Remove(role);
        }
    }

    private void OnSelectedRoleRemoveClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        if (ViewModel.EditorInteraction.SelectedRole is WorkspaceRoleEditorViewModel role)
        {
            ViewModel.Workspace.Editor.Remove(role);
            ViewModel.EditorInteraction.SelectRole(null);
        }
    }

    private void OnMonitorPreviewRoleSelected(object? sender, WorkspaceRoleSelectedEventArgs args)
    {
        _ = sender;
        ViewModel.EditorInteraction.SelectRole(args.Role);
    }

    private async void OnOpenApplicationPickerClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        await RunGuardedAsync(async () =>
        {
            await ViewModel.Discovery.RefreshAsync();
            ViewModel.EditorInteraction.OpenApplicationPicker();
        });
    }

    private void OnApplicationPickerBackdropTapped(object sender, TappedRoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        ViewModel.EditorInteraction.CloseApplicationPicker();
    }

    private void OnApplicationPickerCloseClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        ViewModel.EditorInteraction.CloseApplicationPicker();
    }

    private void OnApplicationSearchResultButtonClick(object sender, RoutedEventArgs args)
    {
        _ = args;
        if (sender is FrameworkElement { Tag: ObservedWindowViewModel window })
        {
            ViewModel.EditorInteraction.ChooseWindow(window);
        }
    }

    private void OnMonitorPickerBackdropTapped(object sender, TappedRoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        ViewModel.EditorInteraction.CloseMonitorPicker();
    }

    private void OnMonitorPickerCloseClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        ViewModel.EditorInteraction.CloseMonitorPicker();
    }

    private void OnMonitorChoiceClick(object sender, RoutedEventArgs args)
    {
        _ = args;
        if (sender is FrameworkElement { Tag: string monitor })
        {
            ViewModel.EditorInteraction.ConfirmMonitor(ViewModel.Workspace.Editor, monitor);
        }
    }

    private void OnPlacementPresetClick(object sender, RoutedEventArgs args)
    {
        _ = args;
        if (sender is not FrameworkElement { Tag: string preset } ||
            ViewModel.EditorInteraction.SelectedRole is not WorkspaceRoleEditorViewModel role ||
            !Enum.TryParse(preset, ignoreCase: true, out LayoutPresetKind layoutPreset))
        {
            return;
        }

        ViewModel.Workspace.Editor.ApplyLayoutPreset(role.Monitor, layoutPreset);
    }

    private void OnInterventionRoleClick(object sender, RoutedEventArgs args)
    {
        _ = args;
        if (sender is FrameworkElement element &&
            (element.Tag as WorkspaceRoleEditorViewModel ?? element.DataContext as WorkspaceRoleEditorViewModel) is { } role)
        {
            ViewModel.EditorInteraction.SelectRole(role);
        }
    }

    private void OnInterventionShortcutClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        if (ViewModel.EditorInteraction.SelectedRole is { } role)
        {
            _globalShortcuts.Suspend();
            ViewModel.EditorInteraction.OpenShortcutRecorder(role);
        }
    }

    private void OnWorkspaceShortcutClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        _globalShortcuts.Suspend();
        ViewModel.EditorInteraction.OpenWorkspaceShortcutRecorder(ViewModel.Workspace.Editor);
    }

    private void OnShortcutRecorderCloseClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        ViewModel.EditorInteraction.CloseShortcutRecorder();
        _globalShortcuts.Reactivate();
    }

    private void OnShortcutRecorderClearClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        ViewModel.EditorInteraction.ClearRecordedShortcut();
        _globalShortcuts.Reactivate();
    }

    private void OnShortcutRecorderBackdropTapped(object sender, TappedRoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        ViewModel.EditorInteraction.CloseShortcutRecorder();
        _globalShortcuts.Reactivate();
    }

    private async void OnAddObservedWindowClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: ObservedWindowViewModel window })
        {
            await AddObservedWindowAsync(window);
        }
    }

    private async void OnObservedWindowItemClick(object sender, ItemClickEventArgs args)
    {
        _ = sender;
        if (args.ClickedItem is ObservedWindowViewModel window)
        {
            await AddObservedWindowAsync(window);
        }
    }

    private Task AddObservedWindowAsync(ObservedWindowViewModel window) => RunGuardedAsync(() =>
    {
        ViewModel.Workspace.Editor.AddObservedWindow(window);
        return Task.CompletedTask;
    });

    private void OnObservedWindowItemsDragStarting(object sender, DragItemsStartingEventArgs args)
    {
        _ = sender;
        if (args.Items.FirstOrDefault() is ObservedWindowViewModel window)
        {
            _workspaceDragDropService.StartObservedWindow(args.Data, window);
        }
    }

    private void OnWorkspaceRoleDragStarting(UIElement sender, DragStartingEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel role })
        {
            _workspaceDragDropService.StartWorkspaceRole(args.Data, role);
        }
    }

    private void OnWorkspaceDragOver(object sender, DragEventArgs args)
    {
        _ = sender;
        if (_workspaceDragDropService.CanDrop(args.DataView))
        {
            args.AcceptedOperation = args.DataView.RequestedOperation;
        args.DragUIOverride.Caption = _text["DragWorkspaceCaption"];
            args.Handled = true;
        }
    }

    private void OnWorkspaceRoleDrop(object sender, DragEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel beforeRole })
        {
            CompleteWorkspaceDrop(args, beforeRole);
        }
    }

    private void OnWorkspaceDropAtEnd(object sender, DragEventArgs args)
    {
        _ = sender;
        CompleteWorkspaceDrop(args, null);
    }

    private void CompleteWorkspaceDrop(
        DragEventArgs args,
        WorkspaceRoleEditorViewModel? beforeRole)
    {
        bool changed = _workspaceDragDropService.Drop(
            args.DataView,
            ViewModel.Workspace.Editor,
            beforeRole);
        args.AcceptedOperation = changed
            ? args.DataView.RequestedOperation
            : DataPackageOperation.None;
        args.Handled = changed;
    }

    private async void OnBrowseExecutableClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(async () =>
        {
            string? executablePath = await _executablePicker.PickAsync(this);
            if (executablePath is not null)
            {
                ViewModel.EditorInteraction.ChooseExecutable(executablePath);
            }
        });
    }

    private async void OnDeleteWorkspaceClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(async () =>
        {
            await ViewModel.Workspace.DeleteActiveAsync();
            ResetEditorInteraction();
        });
    }

    private void OnCancelWorkspaceClick(object sender, RoutedEventArgs args)
    {
        ViewModel.Workspace.CancelEditor();
        ResetEditorInteraction();
    }

    private async void OnSaveWorkspaceClick(object sender, RoutedEventArgs args)
    {
        _ = args;
        if (sender is not Button saveButton)
        {
            return;
        }

        saveButton.IsEnabled = false;
        ViewModel.Status.Clear();
        try
        {
            await ViewModel.Workspace.SaveEditorAsync();
            ResetEditorInteraction();
        }
        catch (Exception error)
        {
            ViewModel.Status.Report(error);
        }
        finally
        {
            saveButton.IsEnabled = true;
        }
    }

    private async void OnStartWithWindowsToggled(object sender, RoutedEventArgs args)
    {
        ToggleSwitch toggle = (ToggleSwitch)sender;
        await RunGuardedAsync(() =>
        {
            ViewModel.Settings.SetStartWithWindows(toggle.IsOn);
            return Task.CompletedTask;
        });
        toggle.IsOn = ViewModel.Settings.StartWithWindows;
    }

    private void ResetEditorInteraction()
    {
        _globalShortcuts.Reactivate();
        ViewModel.EditorInteraction.Reset();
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
