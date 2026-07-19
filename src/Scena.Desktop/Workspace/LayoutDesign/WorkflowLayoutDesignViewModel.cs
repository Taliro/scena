using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Discovery.Monitors;
using Scena.Desktop.Workspace.Editing;
using Scena.Desktop.Workspace.LayoutPresets;
using Scena.Layouts.Model;
using Scena.Layouts.Presets;

namespace Scena.Desktop.Workspace.LayoutDesign;

public sealed class WorkflowLayoutDesignViewModel : ObservableObject, IDisposable
{
    private static readonly HashSet<string> LayoutProperties =
    [
        nameof(WorkflowRoleEditorViewModel.DisplayName),
        nameof(WorkflowRoleEditorViewModel.Monitor),
        nameof(WorkflowRoleEditorViewModel.Slot),
        nameof(WorkflowRoleEditorViewModel.Order),
        nameof(WorkflowRoleEditorViewModel.Orientation),
        nameof(WorkflowRoleEditorViewModel.Weight),
        nameof(WorkflowRoleEditorViewModel.IsIntervention),
    ];

    private readonly WorkflowEditorViewModel _editor;
    private readonly IObservedMonitorSource _monitorSource;
    private readonly ILayoutPresetProjector _presetProjector;
    private readonly ObservableCollection<WorkflowMonitorPreviewViewModel> _mutablePreviews = [];
    private readonly ObservableCollection<WorkflowRoleEditorViewModel> _mutableInterventions = [];
    private readonly HashSet<WorkflowRoleEditorViewModel> _subscribedRoles = [];
    private bool _isApplyingLayout;
    private bool _isDisposed;

    public WorkflowLayoutDesignViewModel(
        WorkflowEditorViewModel editor,
        IObservedMonitorSource monitorSource,
        ILayoutPresetProjector presetProjector)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        _monitorSource = monitorSource ?? throw new ArgumentNullException(nameof(monitorSource));
        _presetProjector = presetProjector ?? throw new ArgumentNullException(nameof(presetProjector));
        Previews = new ReadOnlyObservableCollection<WorkflowMonitorPreviewViewModel>(_mutablePreviews);
        Interventions = new ReadOnlyObservableCollection<WorkflowRoleEditorViewModel>(_mutableInterventions);

        _editor.Roles.CollectionChanged += OnRolesCollectionChanged;
        ((INotifyCollectionChanged)_monitorSource.Monitors).CollectionChanged += OnObservedMonitorsChanged;
        RefreshRoleSubscriptions();
        Rebuild();
    }

    public ReadOnlyObservableCollection<WorkflowMonitorPreviewViewModel> Previews { get; }

    public ReadOnlyObservableCollection<WorkflowRoleEditorViewModel> Interventions { get; }

    public bool HasInterventions => Interventions.Count > 0;

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _editor.Roles.CollectionChanged -= OnRolesCollectionChanged;
        ((INotifyCollectionChanged)_monitorSource.Monitors).CollectionChanged -= OnObservedMonitorsChanged;
        foreach (WorkflowRoleEditorViewModel role in _subscribedRoles)
        {
            role.PropertyChanged -= OnRolePropertyChanged;
        }

        _subscribedRoles.Clear();
        _isDisposed = true;
    }

    private void OnRolesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        RefreshRoleSubscriptions();
        Rebuild();
    }

    private void OnObservedMonitorsChanged(object? sender, NotifyCollectionChangedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        Rebuild();
    }

    private void OnRolePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (_isApplyingLayout ||
            sender is not WorkflowRoleEditorViewModel ||
            eventArgs.PropertyName is null ||
            !LayoutProperties.Contains(eventArgs.PropertyName))
        {
            return;
        }

        Rebuild();
    }

    private void RefreshRoleSubscriptions()
    {
        WorkflowRoleEditorViewModel[] removedRoles = _subscribedRoles
            .Where(role => !_editor.Roles.Contains(role))
            .ToArray();
        foreach (WorkflowRoleEditorViewModel role in removedRoles)
        {
            role.PropertyChanged -= OnRolePropertyChanged;
            _subscribedRoles.Remove(role);
        }

        foreach (WorkflowRoleEditorViewModel role in _editor.Roles.Where(role => _subscribedRoles.Add(role)))
        {
            role.PropertyChanged += OnRolePropertyChanged;
        }
    }

    private void Rebuild()
    {
        if (_isDisposed || _isApplyingLayout)
        {
            return;
        }

        NormalizeMonitorTargets();
        WorkflowRoleEditorViewModel[] persistentRoles = _editor.Roles
            .Where(role => !role.IsIntervention)
            .ToArray();
        ReplaceInterventions(_editor.Roles.Where(role => role.IsIntervention));
        ReplacePreviews(persistentRoles);
    }

    private void NormalizeMonitorTargets()
    {
        if (_monitorSource.Monitors.Count == 0)
        {
            return;
        }

        _isApplyingLayout = true;
        try
        {
            WorkflowRoleEditorViewModel[] roles = _editor.Roles
                .Where(role => !role.IsIntervention)
                .ToArray();
            Dictionary<string, ObservedMonitorViewModel> resolvedTargets =
                new(StringComparer.OrdinalIgnoreCase);
            HashSet<string> occupiedMonitors = new(StringComparer.OrdinalIgnoreCase);
            string[] requestedTargets = roles
                .Select(role => role.Monitor)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (string target in requestedTargets)
            {
                ObservedMonitorViewModel? monitor = _monitorSource.Monitors.FirstOrDefault(candidate =>
                    string.Equals(target, candidate.Id, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(target, candidate.DeviceName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(target, LegacyMonitorName(candidate.Ordinal), StringComparison.OrdinalIgnoreCase));
                if (monitor is null)
                {
                    continue;
                }

                resolvedTargets[target] = monitor;
                occupiedMonitors.Add(monitor.DeviceName);
            }

            foreach (string staleTarget in requestedTargets.Where(target => !resolvedTargets.ContainsKey(target)))
            {
                ObservedMonitorViewModel monitor = _monitorSource.Monitors.FirstOrDefault(candidate =>
                                                       !occupiedMonitors.Contains(candidate.DeviceName)) ??
                                                   _monitorSource.Monitors.First(candidate => candidate.IsPrimary);
                resolvedTargets[staleTarget] = monitor;
                occupiedMonitors.Add(monitor.DeviceName);
            }

            foreach (WorkflowRoleEditorViewModel role in roles)
            {
                role.Monitor = resolvedTargets[role.Monitor].DeviceName;
            }
        }
        finally
        {
            _isApplyingLayout = false;
        }
    }

    private void ReplacePreviews(IReadOnlyList<WorkflowRoleEditorViewModel> roles)
    {
        _mutablePreviews.Clear();
        foreach (ObservedMonitorViewModel monitor in _monitorSource.Monitors)
        {
            AddPreview(monitor, roles);
        }
    }

    private void AddPreview(
        ObservedMonitorViewModel monitor,
        IEnumerable<WorkflowRoleEditorViewModel> roles)
    {
        WorkflowRoleEditorViewModel[] monitorRoles = roles
            .Where(role => IsRoleOnMonitor(role, monitor))
            .OrderBy(role => role.Order)
            .ToArray();
        if (monitorRoles.Length == 0)
        {
            return;
        }

        LayoutPresetKind preset = WorkspaceLayoutPreset.Parse(
            monitorRoles[0].Slot,
            monitorRoles[0].Orientation);
        IReadOnlyList<NormalizedBounds> bounds = _presetProjector.Project(
            preset,
            monitorRoles.Select(role => role.Weight).ToArray());
        WorkspacePanePreviewViewModel[] panes = monitorRoles
            .Select((role, index) => new WorkspacePanePreviewViewModel(role, bounds[index]))
            .ToArray();
        _mutablePreviews.Add(new WorkflowMonitorPreviewViewModel(monitor.DeviceName, monitor.DisplayName, panes));
    }

    private void ReplaceInterventions(IEnumerable<WorkflowRoleEditorViewModel> roles)
    {
        _mutableInterventions.Clear();
        foreach (WorkflowRoleEditorViewModel role in roles.OrderBy(role => role.Order))
        {
            _mutableInterventions.Add(role);
        }

        OnPropertyChanged(nameof(HasInterventions));
    }

    private static bool IsRoleOnMonitor(
        WorkflowRoleEditorViewModel role,
        ObservedMonitorViewModel monitor) =>
        string.Equals(role.Monitor, monitor.Id, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(role.Monitor, monitor.DeviceName, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(role.Monitor, LegacyMonitorName(monitor.Ordinal), StringComparison.OrdinalIgnoreCase);

    private static string LegacyMonitorName(int ordinal) => ordinal switch
    {
        0 => "primary",
        1 => "secondary",
        2 => "tertiary",
        _ => $"monitor-{ordinal + 1}",
    };

}
