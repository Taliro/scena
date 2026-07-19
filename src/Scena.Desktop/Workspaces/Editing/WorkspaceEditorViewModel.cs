using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Discovery;
using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Localization;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Workspaces.LayoutPresets;
using Scena.Layouts.Presets;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Workspaces.Editing;

public sealed class WorkspaceEditorViewModel : ObservableObject
{
    private readonly IKeyboardShortcutParser _shortcutParser;
    private readonly IProgramIconProvider _iconProvider;
    private readonly ITextLocalizer _text;
    private string _name;
    private string _shortcut;

    public WorkspaceEditorViewModel(
        Workspace workspace,
        IKeyboardShortcutParser shortcutParser,
        IProgramIconProvider iconProvider,
        ITextLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        _shortcutParser = shortcutParser;
        _iconProvider = iconProvider;
        _text = text;
        Id = workspace.Id;
        _name = workspace.Name.Value;
        _shortcut = workspace.Shortcut?.ToString() ?? string.Empty;
        foreach (WorkspaceRole role in workspace.Roles.OrderBy(role => role.Placement.Order))
        {
            Roles.Add(new WorkspaceRoleEditorViewModel(role, iconProvider, text));
        }
    }

    public WorkspaceId Id { get; }

    public ObservableCollection<WorkspaceRoleEditorViewModel> Roles { get; } = [];

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Shortcut
    {
        get => _shortcut;
        set
        {
            if (SetProperty(ref _shortcut, value))
            {
                OnPropertyChanged(nameof(ShortcutDisplay));
            }
        }
    }

    public string ShortcutDisplay => string.IsNullOrWhiteSpace(Shortcut)
        ? _text["DefineShortcut"]
        : Shortcut;

    public WorkspaceRoleEditorViewModel AddObservedWindow(ObservedWindowViewModel window) =>
        AddObservedWindow(window, "primary");

    public WorkspaceRoleEditorViewModel AddObservedWindow(ObservedWindowViewModel window, string monitor)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor);

        string launchTarget = window.LaunchTarget;
        if (string.IsNullOrWhiteSpace(launchTarget))
        {
            throw new InvalidOperationException(_text["LaunchTargetUnavailable"]);
        }

        string displayName = !string.IsNullOrWhiteSpace(window.ProcessName)
            ? window.ProcessName
            : window.Title;
        ProgramReference program = new(
            CreateProgramId(),
            displayName,
            launchTarget,
            ProgramOrigin.Observed,
            window.LaunchKind,
            window.ExecutablePath,
            window.WindowMatch);

        return AddProgram(program, monitor);
    }

    public WorkspaceRoleEditorViewModel AddExecutable(string executablePath) =>
        AddExecutable(executablePath, "primary");

    public WorkspaceRoleEditorViewModel AddExecutable(string executablePath, string monitor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor);
        string displayName = Path.GetFileNameWithoutExtension(executablePath);
        ProgramReference program = new(
            CreateProgramId(),
            displayName,
            executablePath,
            ProgramOrigin.Installed,
            ProgramLaunchKind.Executable,
            executablePath);

        return AddProgram(program, monitor);
    }

    public void Remove(WorkspaceRoleEditorViewModel role)
    {
        ArgumentNullException.ThrowIfNull(role);
        Roles.Remove(role);
        NormalizeOrder();
    }

    public void ApplyLayoutPreset(string monitor, LayoutPresetKind preset)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor);
        foreach (WorkspaceRoleEditorViewModel role in Roles.Where(role =>
                     !role.IsIntervention &&
                     string.Equals(role.Monitor, monitor, StringComparison.OrdinalIgnoreCase)))
        {
            role.Slot = WorkspaceLayoutPreset.ToSlot(preset);
            role.Orientation = OrientationFor(preset, role.Orientation);
            role.Weight = 1D;
        }
    }

    public void Move(WorkspaceRoleEditorViewModel role, int delta)
    {
        ArgumentNullException.ThrowIfNull(role);
        int current = Roles.IndexOf(role);
        if (current < 0)
        {
            return;
        }

        int target = Math.Clamp(current + delta, 0, Roles.Count - 1);
        if (current == target)
        {
            return;
        }

        Roles.Move(current, target);
        NormalizeOrder();
    }

    public void MoveBefore(
        WorkspaceRoleEditorViewModel role,
        WorkspaceRoleEditorViewModel beforeRole)
    {
        ArgumentNullException.ThrowIfNull(role);
        ArgumentNullException.ThrowIfNull(beforeRole);
        int current = Roles.IndexOf(role);
        int target = Roles.IndexOf(beforeRole);
        if (current < 0 || target < 0 || current == target)
        {
            return;
        }

        Roles.Move(current, current < target ? target - 1 : target);
        NormalizeOrder();
    }

    public void MoveToEnd(WorkspaceRoleEditorViewModel role)
    {
        ArgumentNullException.ThrowIfNull(role);
        int current = Roles.IndexOf(role);
        if (current < 0 || current == Roles.Count - 1)
        {
            return;
        }

        Roles.Move(current, Roles.Count - 1);
        NormalizeOrder();
    }

    public Workspace Build()
    {
        ValidateForSave();
        NormalizeOrder();
        return new Workspace(
            Id,
            new WorkspaceName(Name),
            Roles.Select(role => role.Build(_shortcutParser)),
            string.IsNullOrWhiteSpace(Shortcut) ? null : _shortcutParser.Parse(Shortcut));
    }

    private void ValidateForSave()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new InvalidOperationException(_text["WorkspaceNameRequired"]);
        }

        WorkspaceRoleEditorViewModel? unnamedRole = Roles.FirstOrDefault(role =>
            string.IsNullOrWhiteSpace(role.DisplayName));
        if (unnamedRole is not null)
        {
            throw new InvalidOperationException(_text["ApplicationNameRequired"]);
        }

        WorkspaceRoleEditorViewModel? interventionWithoutShortcut = Roles.FirstOrDefault(role =>
            role.IsIntervention && string.IsNullOrWhiteSpace(role.Shortcut));
        if (interventionWithoutShortcut is not null)
        {
            throw new InvalidOperationException(
                _text.Format("InterventionShortcutRequiredFormat", interventionWithoutShortcut.DisplayName));
        }
    }

    private WorkspaceRoleEditorViewModel AddProgram(ProgramReference program, string monitor)
    {
        PrepareMonitorForAddition(monitor);
        PlacementPreference placement = new(
            new MonitorTarget(monitor),
            new LayoutSlotId(WorkspaceLayoutPreset.ToSlot(LayoutPresetKind.Rows)),
            Roles.Count,
            SplitOrientation.Vertical,
            1D);
        WorkspaceRole role = WorkspaceRole.Create(
            new WorkspaceRoleName(program.DisplayName),
            program,
            placement);
        WorkspaceRoleEditorViewModel editor = new(role, _iconProvider, _text);
        Roles.Add(editor);
        return editor;
    }

    private void PrepareMonitorForAddition(string monitor)
    {
        foreach (WorkspaceRoleEditorViewModel role in Roles.Where(role =>
                     !role.IsIntervention &&
                     string.Equals(role.Monitor, monitor, StringComparison.OrdinalIgnoreCase)))
        {
            role.Slot = WorkspaceLayoutPreset.ToSlot(LayoutPresetKind.Rows);
            role.Orientation = SplitOrientation.Vertical;
            role.Weight = 1D;
        }
    }

    private static SplitOrientation OrientationFor(
        LayoutPresetKind preset,
        SplitOrientation fallback) => preset switch
        {
            LayoutPresetKind.Columns => SplitOrientation.Horizontal,
            LayoutPresetKind.Rows => SplitOrientation.Vertical,
            _ => fallback,
        };

    private static ProgramId CreateProgramId() => new(Guid.NewGuid().ToString("N"));

    private void NormalizeOrder()
    {
        for (int index = 0; index < Roles.Count; index++)
        {
            Roles[index].Order = index;
        }
    }
}
