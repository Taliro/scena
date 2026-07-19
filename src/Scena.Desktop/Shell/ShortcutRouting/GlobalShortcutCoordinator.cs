using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Scena.Desktop.Interventions.Coordination;
using Scena.Desktop.Interventions.Hotkeys;
using Scena.Desktop.Localization;
using Scena.Desktop.Shell.Status;
using Scena.Desktop.Workspace;
using Scena.Workflows.Interventions;
using Scena.Workflows.Model;

namespace Scena.Desktop.Shell.ShortcutRouting;

public sealed class GlobalShortcutCoordinator : IGlobalShortcutCoordinator, IDisposable
{
    private static readonly KeyboardShortcut SwitcherShortcut =
        new(ShortcutModifiers.Control, "SPACE");

    private readonly IGlobalHotkeyRegistry _registry;
    private readonly IInterventionCoordinator _interventions;
    private readonly WorkflowWorkspaceViewModel _workspace;
    private readonly ShellStatusViewModel _status;
    private readonly ITextLocalizer _text;
    private readonly Dictionary<KeyboardShortcut, Func<Task>> _actions = [];
    private bool _attached;
    private bool _suspended;
    private bool _disposed;
    private Func<Task>? _openSwitcherAsync;

    public GlobalShortcutCoordinator(
        IGlobalHotkeyRegistry registry,
        IInterventionCoordinator interventions,
        WorkflowWorkspaceViewModel workspace,
        ShellStatusViewModel status,
        ITextLocalizer text)
    {
        _registry = registry;
        _interventions = interventions;
        _workspace = workspace;
        _status = status;
        _text = text;
        _workspace.ActiveWorkflowChanged += OnActiveWorkspaceChanged;
        _registry.HotkeyFired += OnHotkeyFired;
    }

    public void Attach(Window window, Func<Task> openSwitcherAsync)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(openSwitcherAsync);
        _registry.Attach(window);
        _openSwitcherAsync = openSwitcherAsync;
        _attached = true;
        RefreshRegistrations();
    }

    public async Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        if (_attached)
        {
            _registry.Clear();
        }

        _actions.Clear();
        await _interventions.ShutdownAsync(cancellationToken);
    }

    public void Suspend()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_attached || _suspended)
        {
            return;
        }

        _registry.Clear();
        _suspended = true;
    }

    public void Reactivate()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_attached || !_suspended)
        {
            return;
        }

        _suspended = false;
        _registry.Replace(_actions.Keys);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _workspace.ActiveWorkflowChanged -= OnActiveWorkspaceChanged;
        _registry.HotkeyFired -= OnHotkeyFired;
        _actions.Clear();
        _openSwitcherAsync = null;
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private void OnActiveWorkspaceChanged(Workflow workflow)
    {
        _ = workflow;
        try
        {
            RefreshRegistrations();
        }
        catch (Exception error)
        {
            _status.Report(error);
        }
    }

    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly", Justification = "The native event boundary observes the asynchronous action in its handler.")]
    private async void OnHotkeyFired(object? sender, GlobalHotkeyFiredEventArgs args)
    {
        _ = sender;
        try
        {
            if (_actions.TryGetValue(args.Shortcut, out Func<Task>? action))
            {
                await action();
            }
        }
        catch (Exception error)
        {
            _status.Report(error);
        }
    }

    private void RefreshRegistrations()
    {
        _actions.Clear();
        if (_openSwitcherAsync is not null)
        {
            Add(SwitcherShortcut, _openSwitcherAsync);
        }

        foreach (WorkflowTabViewModel tab in _workspace.Workflows.Where(tab => tab.Workflow.Shortcut is not null))
        {
            AddUserAction(tab.Workflow.Shortcut!, () => tab.SelectCommand.ExecuteAsync(null));
        }

        if (_workspace.ActiveWorkflow is { } activeWorkflow)
        {
            foreach (WorkflowRole role in activeWorkflow.Roles.Where(role => role.Intervention is not null))
            {
                AddUserAction(role.Intervention!.Shortcut, () => _interventions.ToggleAsync(role));
            }
        }

        if (_attached && !_suspended)
        {
            _registry.Replace(_actions.Keys);
        }
    }

    private void Add(KeyboardShortcut shortcut, Func<Task> action)
    {
        if (!_actions.TryAdd(shortcut, action))
        {
            throw new InvalidOperationException(_text.Format("ShortcutConflictFormat", shortcut));
        }
    }

    private void AddUserAction(KeyboardShortcut shortcut, Func<Task> action)
    {
        if (shortcut == SwitcherShortcut)
        {
            return;
        }

        Add(shortcut, action);
    }
}
