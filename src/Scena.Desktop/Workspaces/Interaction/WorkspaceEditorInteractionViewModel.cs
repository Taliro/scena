using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Discovery;
using Scena.Desktop.Localization;
using Scena.Desktop.Workspaces.Editing;

namespace Scena.Desktop.Workspaces.Interaction;

public sealed class WorkspaceEditorInteractionViewModel(
    IObservedWindowSource observedWindows,
    IObservedWindowFilter windowFilter,
    ITextLocalizer text) : ObservableObject
{
    private string _searchQuery = string.Empty;
    private bool _isApplicationPickerOpen;
    private bool _isMonitorPickerOpen;
    private bool _isShortcutRecorderOpen;
    private ObservedWindowViewModel? _pendingWindow;
    private string? _pendingExecutablePath;
    private WorkspaceRoleEditorViewModel? _selectedRole;
    private WorkspaceRoleEditorViewModel? _shortcutRole;
    private WorkspaceEditorViewModel? _shortcutWorkspace;

    public ObservableCollection<ObservedWindowViewModel> SearchResults { get; } = [];

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
            {
                RefreshResults();
            }
        }
    }

    public bool IsApplicationPickerOpen
    {
        get => _isApplicationPickerOpen;
        private set => SetProperty(ref _isApplicationPickerOpen, value);
    }

    public bool IsMonitorPickerOpen
    {
        get => _isMonitorPickerOpen;
        private set => SetProperty(ref _isMonitorPickerOpen, value);
    }

    public bool IsShortcutRecorderOpen
    {
        get => _isShortcutRecorderOpen;
        private set => SetProperty(ref _isShortcutRecorderOpen, value);
    }

    public string ShortcutRecorderTitle => _shortcutRole is null
        ? text["WorkspaceShortcutTitle"]
        : text.Format("RoleShortcutTitleFormat", _shortcutRole.DisplayName);

    public bool HasNoSearchResults => SearchResults.Count == 0;

    public string PendingDisplayName => _pendingWindow?.Title
        ?? Path.GetFileNameWithoutExtension(_pendingExecutablePath)
        ?? text["ApplicationFallback"];

    public WorkspaceRoleEditorViewModel? SelectedRole
    {
        get => _selectedRole;
        private set
        {
            if (SetProperty(ref _selectedRole, value))
            {
                OnPropertyChanged(nameof(HasSelectedRole));
            }
        }
    }

    public bool HasSelectedRole => SelectedRole is not null;

    public void OpenApplicationPicker()
    {
        SearchQuery = string.Empty;
        RefreshResults();
        IsApplicationPickerOpen = true;
    }

    public void CloseApplicationPicker() => IsApplicationPickerOpen = false;

    public void ChooseWindow(ObservedWindowViewModel window)
    {
        _pendingWindow = window ?? throw new ArgumentNullException(nameof(window));
        _pendingExecutablePath = null;
        OpenMonitorPicker();
    }

    public void ChooseExecutable(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        _pendingWindow = null;
        _pendingExecutablePath = executablePath;
        OpenMonitorPicker();
    }

    public WorkspaceRoleEditorViewModel ConfirmMonitor(
        WorkspaceEditorViewModel editor,
        string monitor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor);

        WorkspaceRoleEditorViewModel role = _pendingWindow is not null
            ? editor.AddObservedWindow(_pendingWindow, monitor)
            : editor.AddExecutable(
                _pendingExecutablePath ?? throw new InvalidOperationException(text["NoApplicationSelected"]),
                monitor);

        SelectedRole = role;
        CloseMonitorPicker();
        return role;
    }

    public void CloseMonitorPicker()
    {
        IsMonitorPickerOpen = false;
        _pendingWindow = null;
        _pendingExecutablePath = null;
        OnPropertyChanged(nameof(PendingDisplayName));
    }

    public void SelectRole(WorkspaceRoleEditorViewModel? role) => SelectedRole = role;

    public void OpenShortcutRecorder(WorkspaceRoleEditorViewModel role)
    {
        ArgumentNullException.ThrowIfNull(role);
        _shortcutRole = role;
        _shortcutWorkspace = null;
        OnPropertyChanged(nameof(ShortcutRecorderTitle));
        IsShortcutRecorderOpen = true;
    }

    public void OpenWorkspaceShortcutRecorder(WorkspaceEditorViewModel editor)
    {
        _shortcutRole = null;
        _shortcutWorkspace = editor ?? throw new ArgumentNullException(nameof(editor));
        OnPropertyChanged(nameof(ShortcutRecorderTitle));
        IsShortcutRecorderOpen = true;
    }

    public void ApplyRecordedShortcut(string shortcut)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shortcut);
        if (_shortcutRole is not null)
        {
            _shortcutRole.Shortcut = shortcut;
        }
        else if (_shortcutWorkspace is not null)
        {
            _shortcutWorkspace.Shortcut = shortcut;
        }

        CloseShortcutRecorder();
    }

    public void ClearRecordedShortcut()
    {
        if (_shortcutRole is not null)
        {
            _shortcutRole.Shortcut = string.Empty;
        }
        else if (_shortcutWorkspace is not null)
        {
            _shortcutWorkspace.Shortcut = string.Empty;
        }

        CloseShortcutRecorder();
    }

    public void CloseShortcutRecorder()
    {
        IsShortcutRecorderOpen = false;
        _shortcutRole = null;
        _shortcutWorkspace = null;
    }

    public void Reset()
    {
        IsApplicationPickerOpen = false;
        CloseMonitorPicker();
        CloseShortcutRecorder();
        SelectedRole = null;
        SearchQuery = string.Empty;
    }

    private void OpenMonitorPicker()
    {
        IsApplicationPickerOpen = false;
        IsMonitorPickerOpen = true;
        OnPropertyChanged(nameof(PendingDisplayName));
    }

    private void RefreshResults()
    {
        SearchResults.Clear();
        foreach (ObservedWindowViewModel window in windowFilter.Filter(observedWindows.AvailableWindows, SearchQuery))
        {
            SearchResults.Add(window);
        }

        OnPropertyChanged(nameof(HasNoSearchResults));
    }
}
