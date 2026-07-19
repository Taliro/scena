using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Discovery;
using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Localization;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Workspace.LayoutPresets;
using Scena.Layouts.Presets;
using Scena.Workflows.Identity;
using Scena.Workflows.Matching;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;
using Scena.Workflows.Programs;

namespace Scena.Desktop.Workspace.Editing;

public sealed class WorkflowEditorViewModel : ObservableObject
{
    private readonly IKeyboardShortcutParser _shortcutParser;
    private readonly IProgramIconProvider _iconProvider;
    private readonly ITextLocalizer _text;
    private string _name;
    private string _shortcut;

    public WorkflowEditorViewModel(
        Workflow workflow,
        IKeyboardShortcutParser shortcutParser,
        IProgramIconProvider iconProvider,
        ITextLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        _shortcutParser = shortcutParser;
        _iconProvider = iconProvider;
        _text = text;
        Id = workflow.Id;
        _name = workflow.Name.Value;
        _shortcut = workflow.Shortcut?.ToString() ?? string.Empty;
        foreach (WorkflowRole role in workflow.Roles.OrderBy(role => role.Placement.Order))
        {
            Roles.Add(new WorkflowRoleEditorViewModel(role, iconProvider, text));
        }
    }

    public WorkflowId Id { get; }

    public ObservableCollection<WorkflowRoleEditorViewModel> Roles { get; } = [];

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

    public WorkflowRoleEditorViewModel AddObservedWindow(ObservedWindowViewModel window) =>
        AddObservedWindow(window, "primary");

    public WorkflowRoleEditorViewModel AddObservedWindow(ObservedWindowViewModel window, string monitor)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor);

        string launchTarget = !string.IsNullOrWhiteSpace(window.ExecutablePath)
            ? window.ExecutablePath
            : window.ProcessName;
        if (string.IsNullOrWhiteSpace(launchTarget))
        {
            throw new InvalidOperationException(_text["LaunchTargetUnavailable"]);
        }

        string displayName = !string.IsNullOrWhiteSpace(window.ProcessName)
            ? window.ProcessName
            : window.Title;
        WindowMatchCriteria matcher = new(
            string.IsNullOrWhiteSpace(window.ClassName) ? null : window.ClassName,
            window.Title);
        ProgramReference program = new(
            CreateProgramId(),
            displayName,
            launchTarget,
            ProgramOrigin.Observed,
            ProgramLaunchKind.Executable,
            window.ExecutablePath,
            matcher);

        return AddProgram(program, monitor);
    }

    public WorkflowRoleEditorViewModel AddExecutable(string executablePath) =>
        AddExecutable(executablePath, "primary");

    public WorkflowRoleEditorViewModel AddExecutable(string executablePath, string monitor)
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

    public void Remove(WorkflowRoleEditorViewModel role)
    {
        ArgumentNullException.ThrowIfNull(role);
        Roles.Remove(role);
        NormalizeOrder();
    }

    public void ApplyLayoutPreset(string monitor, LayoutPresetKind preset)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(monitor);
        foreach (WorkflowRoleEditorViewModel role in Roles.Where(role =>
                     !role.IsIntervention &&
                     string.Equals(role.Monitor, monitor, StringComparison.OrdinalIgnoreCase)))
        {
            role.LayoutPreset = preset;
            role.Weight = 1D;
        }
    }

    public void Move(WorkflowRoleEditorViewModel role, int delta)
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
        WorkflowRoleEditorViewModel role,
        WorkflowRoleEditorViewModel beforeRole)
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

    public void MoveToEnd(WorkflowRoleEditorViewModel role)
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

    public Workflow Build()
    {
        ValidateForSave();
        NormalizeOrder();
        return new Workflow(
            Id,
            new WorkflowName(Name),
            Roles.Select(role => role.Build(_shortcutParser)),
            string.IsNullOrWhiteSpace(Shortcut) ? null : _shortcutParser.Parse(Shortcut));
    }

    private void ValidateForSave()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new InvalidOperationException(_text["WorkspaceNameRequired"]);
        }

        WorkflowRoleEditorViewModel? unnamedRole = Roles.FirstOrDefault(role =>
            string.IsNullOrWhiteSpace(role.DisplayName));
        if (unnamedRole is not null)
        {
            throw new InvalidOperationException(_text["ApplicationNameRequired"]);
        }

        WorkflowRoleEditorViewModel? interventionWithoutShortcut = Roles.FirstOrDefault(role =>
            role.IsIntervention && string.IsNullOrWhiteSpace(role.Shortcut));
        if (interventionWithoutShortcut is not null)
        {
            throw new InvalidOperationException(
                _text.Format("InterventionShortcutRequiredFormat", interventionWithoutShortcut.DisplayName));
        }
    }

    private WorkflowRoleEditorViewModel AddProgram(ProgramReference program, string monitor)
    {
        PrepareMonitorForAddition(monitor);
        PlacementPreference placement = new(
            new MonitorTarget(monitor),
            new LayoutSlotId(WorkspaceLayoutPreset.ToSlot(LayoutPresetKind.Rows)),
            Roles.Count,
            SplitOrientation.Vertical,
            1D);
        WorkflowRole role = WorkflowRole.Create(
            new WorkflowRoleName(program.DisplayName),
            program,
            placement);
        WorkflowRoleEditorViewModel editor = new(role, _iconProvider, _text);
        Roles.Add(editor);
        return editor;
    }

    private void PrepareMonitorForAddition(string monitor)
    {
        foreach (WorkflowRoleEditorViewModel role in Roles.Where(role =>
                     !role.IsIntervention &&
                     string.Equals(role.Monitor, monitor, StringComparison.OrdinalIgnoreCase)))
        {
            role.Orientation = SplitOrientation.Vertical;
            role.LayoutPreset = LayoutPresetKind.Rows;
            role.Weight = 1D;
        }
    }

    private static ProgramId CreateProgramId() => new(Guid.NewGuid().ToString("N"));

    private void NormalizeOrder()
    {
        for (int index = 0; index < Roles.Count; index++)
        {
            Roles[index].Order = index;
        }
    }
}
