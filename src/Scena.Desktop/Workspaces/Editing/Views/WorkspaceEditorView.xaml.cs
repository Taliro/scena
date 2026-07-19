using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Scena.Desktop.Discovery;
using Scena.Desktop.LayoutEditor.Controls;
using Scena.Desktop.LayoutEditor.Events;
using Scena.Layouts.Presets;

namespace Scena.Desktop.Workspaces.Editing.Views;

public sealed partial class WorkspaceEditorView : UserControl
{
    private WorkspaceEditorViewDependencies? _dependencies;

    public WorkspaceEditorView()
    {
        InitializeComponent();
    }

    public void Configure(WorkspaceEditorViewDependencies dependencies)
    {
        _dependencies = dependencies ?? throw new ArgumentNullException(nameof(dependencies));
        DataContext = dependencies.ViewModel;
    }

    public bool TryHandleKeyDown(KeyRoutedEventArgs args)
    {
        WorkspaceEditorViewDependencies dependencies = Dependencies;
        if (dependencies.ViewModel.EditorInteraction.IsShortcutRecorderOpen)
        {
            if (dependencies.ShortcutMatcher.IsDismiss(args))
            {
                dependencies.ViewModel.EditorInteraction.CloseShortcutRecorder();
                dependencies.GlobalShortcuts.Reactivate();
            }
            else if (dependencies.ShortcutRecorder.TryCapture(args, out string shortcut))
            {
                dependencies.ViewModel.EditorInteraction.ApplyRecordedShortcut(shortcut);
                dependencies.GlobalShortcuts.Reactivate();
            }

            args.Handled = true;
            return true;
        }

        if (dependencies.ShortcutMatcher.IsDismiss(args) &&
            dependencies.ViewModel.EditorInteraction.IsApplicationPickerOpen)
        {
            dependencies.ViewModel.EditorInteraction.CloseApplicationPicker();
            args.Handled = true;
            return true;
        }

        if (dependencies.ShortcutMatcher.IsDismiss(args) &&
            dependencies.ViewModel.EditorInteraction.IsMonitorPickerOpen)
        {
            dependencies.ViewModel.EditorInteraction.CloseMonitorPicker();
            args.Handled = true;
            return true;
        }

        return false;
    }

    public void ResetInteraction()
    {
        Dependencies.GlobalShortcuts.Reactivate();
        Dependencies.ViewModel.EditorInteraction.Reset();
    }

    private void OnAdaptiveSplitEditorLoaded(object sender, RoutedEventArgs args)
    {
        _ = args;
        ((AdaptiveSplitEditor)sender).ResizeStrategy = Dependencies.SplitResizeStrategy;
    }

    private void OnRoleMoveUpClick(object sender, RoutedEventArgs args) => MoveRole(sender, -1);

    private void OnRoleMoveDownClick(object sender, RoutedEventArgs args) => MoveRole(sender, 1);

    private void MoveRole(object sender, int offset)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel role })
        {
            Dependencies.ViewModel.Workspace.Editor.Move(role, offset);
        }
    }

    private void OnRoleRemoveClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel role })
        {
            Dependencies.ViewModel.Workspace.Editor.Remove(role);
        }
    }

    private void OnSelectedRoleRemoveClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        if (Dependencies.ViewModel.EditorInteraction.SelectedRole is WorkspaceRoleEditorViewModel role)
        {
            Dependencies.ViewModel.Workspace.Editor.Remove(role);
            Dependencies.ViewModel.EditorInteraction.SelectRole(null);
        }
    }

    private void OnMonitorPreviewRoleSelected(object? sender, WorkspaceRoleSelectedEventArgs args)
    {
        _ = sender;
        Dependencies.ViewModel.EditorInteraction.SelectRole(args.Role);
    }

    private async void OnOpenApplicationPickerClick(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        await RunGuardedAsync(async () =>
        {
            await Dependencies.ViewModel.Discovery.RefreshAsync();
            Dependencies.ViewModel.EditorInteraction.OpenApplicationPicker();
        });
    }

    private void OnApplicationPickerBackdropTapped(object sender, TappedRoutedEventArgs args) =>
        Dependencies.ViewModel.EditorInteraction.CloseApplicationPicker();

    private void OnApplicationPickerCloseClick(object sender, RoutedEventArgs args) =>
        Dependencies.ViewModel.EditorInteraction.CloseApplicationPicker();

    private void OnApplicationSearchResultButtonClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { Tag: ObservedWindowViewModel window })
        {
            Dependencies.ViewModel.EditorInteraction.ChooseWindow(window);
        }
    }

    private void OnMonitorPickerBackdropTapped(object sender, TappedRoutedEventArgs args) =>
        Dependencies.ViewModel.EditorInteraction.CloseMonitorPicker();

    private void OnMonitorPickerCloseClick(object sender, RoutedEventArgs args) =>
        Dependencies.ViewModel.EditorInteraction.CloseMonitorPicker();

    private void OnMonitorChoiceClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { Tag: string monitor })
        {
            Dependencies.ViewModel.EditorInteraction.ConfirmMonitor(
                Dependencies.ViewModel.Workspace.Editor,
                monitor);
        }
    }

    private void OnPlacementPresetClick(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement { Tag: string preset } ||
            Dependencies.ViewModel.EditorInteraction.SelectedRole is not WorkspaceRoleEditorViewModel role ||
            !Enum.TryParse(preset, true, out LayoutPresetKind layoutPreset))
        {
            return;
        }

        Dependencies.ViewModel.Workspace.Editor.ApplyLayoutPreset(role.Monitor, layoutPreset);
    }

    private void OnInterventionRoleClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement element &&
            (element.Tag as WorkspaceRoleEditorViewModel ?? element.DataContext as WorkspaceRoleEditorViewModel) is { } role)
        {
            Dependencies.ViewModel.EditorInteraction.SelectRole(role);
        }
    }

    private void OnInterventionShortcutClick(object sender, RoutedEventArgs args)
    {
        if (Dependencies.ViewModel.EditorInteraction.SelectedRole is { } role)
        {
            Dependencies.GlobalShortcuts.Suspend();
            Dependencies.ViewModel.EditorInteraction.OpenShortcutRecorder(role);
        }
    }

    private void OnWorkspaceShortcutClick(object sender, RoutedEventArgs args)
    {
        Dependencies.GlobalShortcuts.Suspend();
        Dependencies.ViewModel.EditorInteraction.OpenWorkspaceShortcutRecorder(
            Dependencies.ViewModel.Workspace.Editor);
    }

    private void OnShortcutRecorderCloseClick(object sender, RoutedEventArgs args) => CloseShortcutRecorder();

    private void OnShortcutRecorderBackdropTapped(object sender, TappedRoutedEventArgs args) => CloseShortcutRecorder();

    private void CloseShortcutRecorder()
    {
        Dependencies.ViewModel.EditorInteraction.CloseShortcutRecorder();
        Dependencies.GlobalShortcuts.Reactivate();
    }

    private void OnShortcutRecorderClearClick(object sender, RoutedEventArgs args)
    {
        Dependencies.ViewModel.EditorInteraction.ClearRecordedShortcut();
        Dependencies.GlobalShortcuts.Reactivate();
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
        if (args.ClickedItem is ObservedWindowViewModel window)
        {
            await AddObservedWindowAsync(window);
        }
    }

    private Task AddObservedWindowAsync(ObservedWindowViewModel window) => RunGuardedAsync(() =>
    {
        Dependencies.ViewModel.Workspace.Editor.AddObservedWindow(window);
        return Task.CompletedTask;
    });

    private void OnObservedWindowItemsDragStarting(object sender, DragItemsStartingEventArgs args)
    {
        if (args.Items.FirstOrDefault() is ObservedWindowViewModel window)
        {
            Dependencies.WorkspaceDragDropService.StartObservedWindow(args.Data, window);
        }
    }

    private void OnWorkspaceRoleDragStarting(UIElement sender, DragStartingEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceRoleEditorViewModel role })
        {
            Dependencies.WorkspaceDragDropService.StartWorkspaceRole(args.Data, role);
        }
    }

    private void OnWorkspaceDragOver(object sender, DragEventArgs args)
    {
        if (Dependencies.WorkspaceDragDropService.CanDrop(args.DataView))
        {
            args.AcceptedOperation = args.DataView.RequestedOperation;
            args.DragUIOverride.Caption = Dependencies.Text["DragWorkspaceCaption"];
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

    private void OnWorkspaceDropAtEnd(object sender, DragEventArgs args) => CompleteWorkspaceDrop(args, null);

    private void CompleteWorkspaceDrop(DragEventArgs args, WorkspaceRoleEditorViewModel? beforeRole)
    {
        bool changed = Dependencies.WorkspaceDragDropService.Drop(
            args.DataView,
            Dependencies.ViewModel.Workspace.Editor,
            beforeRole);
        args.AcceptedOperation = changed ? args.DataView.RequestedOperation : DataPackageOperation.None;
        args.Handled = changed;
    }

    private async void OnBrowseExecutableClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(async () =>
        {
            string? executablePath = await Dependencies.ExecutablePicker.PickAsync(Dependencies.Owner);
            if (executablePath is not null)
            {
                Dependencies.ViewModel.EditorInteraction.ChooseExecutable(executablePath);
            }
        });
    }

    private async void OnDeleteWorkspaceClick(object sender, RoutedEventArgs args)
    {
        await RunGuardedAsync(async () =>
        {
            await Dependencies.ViewModel.Workspace.DeleteActiveAsync();
            ResetInteraction();
        });
    }

    private void OnCancelWorkspaceClick(object sender, RoutedEventArgs args)
    {
        Dependencies.ViewModel.Workspace.CancelEditor();
        ResetInteraction();
    }

    private async void OnSaveWorkspaceClick(object sender, RoutedEventArgs args)
    {
        if (sender is not Button saveButton)
        {
            return;
        }

        saveButton.IsEnabled = false;
        Dependencies.ViewModel.Status.Clear();
        try
        {
            await Dependencies.ViewModel.Workspace.SaveEditorAsync();
            ResetInteraction();
        }
        catch (Exception error)
        {
            Dependencies.ViewModel.Status.Report(error);
        }
        finally
        {
            saveButton.IsEnabled = true;
        }
    }

    private WorkspaceEditorViewDependencies Dependencies =>
        _dependencies ?? throw new InvalidOperationException("The workspace editor view has not been configured.");

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "This is the WinUI workspace editor event boundary.")]
    private async Task RunGuardedAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception error)
        {
            Dependencies.ViewModel.Status.Report(error);
        }
    }
}
