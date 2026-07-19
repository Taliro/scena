using CommunityToolkit.Mvvm.ComponentModel;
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

public sealed class WorkspaceRoleEditorViewModel : ObservableObject
{
    private string _displayName;
    private string _monitor;
    private string _slot;
    private int _order;
    private SplitOrientation _orientation;
    private double _weight;
    private bool _isIntervention;
    private string _shortcut;
    private string _windowClass;
    private string _titleContains;
    private readonly ITextLocalizer _text;

    public WorkspaceRoleEditorViewModel(
        WorkspaceRole role,
        IProgramIconProvider iconProvider,
        ITextLocalizer text)
    {
        _text = text;
        Id = role.Id;
        Program = role.Program;
        Icon = iconProvider.GetIcon(role.Program.ExecutablePath ?? role.Program.LaunchTarget);
        _displayName = role.Name.Value;
        _monitor = role.Placement.Monitor.Value;
        _slot = role.Placement.Slot.Value;
        _order = role.Placement.Order;
        _orientation = role.Placement.Orientation;
        _weight = role.Placement.Weight;
        _isIntervention = role.IsIntervention;
        _shortcut = role.Intervention?.Shortcut.ToString() ?? string.Empty;
        _windowClass = role.Program.WindowMatch?.WindowClass ?? string.Empty;
        _titleContains = role.Program.WindowMatch?.TitleContains ?? string.Empty;
    }

    public WorkspaceRoleId Id { get; }

    public ProgramReference Program { get; }

    public object? Icon { get; }

    public string ProgramDescription => Program.ExecutablePath ?? Program.LaunchTarget;

    public string DisplayName
    {
        get => _displayName;
        set => SetProperty(ref _displayName, value);
    }

    public string Monitor
    {
        get => _monitor;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            SetProperty(ref _monitor, value);
        }
    }

    public int Order
    {
        get => _order;
        set => SetProperty(ref _order, value);
    }

    public string Slot
    {
        get => _slot;
        set
        {
            if (SetProperty(ref _slot, value))
            {
                OnPropertyChanged(nameof(LayoutPreset));
            }
        }
    }

    public LayoutPresetKind LayoutPreset
    {
        get => WorkspaceLayoutPreset.Parse(Slot, Orientation);
        set
        {
            Slot = WorkspaceLayoutPreset.ToSlot(value);
            if (value == LayoutPresetKind.Columns)
            {
                Orientation = SplitOrientation.Horizontal;
            }
            else if (value == LayoutPresetKind.Rows)
            {
                Orientation = SplitOrientation.Vertical;
            }

            OnPropertyChanged();
        }
    }

    public SplitOrientation Orientation
    {
        get => _orientation;
        set
        {
            if (SetProperty(ref _orientation, value))
            {
                OnPropertyChanged(nameof(LayoutPreset));
            }
        }
    }

    public double Weight
    {
        get => _weight;
        set => SetProperty(ref _weight, Math.Max(0.01D, value));
    }

    public bool IsIntervention
    {
        get => _isIntervention;
        set => SetProperty(ref _isIntervention, value);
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

    public string WindowClass
    {
        get => _windowClass;
        set => SetProperty(ref _windowClass, value);
    }

    public string TitleContains
    {
        get => _titleContains;
        set => SetProperty(ref _titleContains, value);
    }

    public WorkspaceRole Build(IKeyboardShortcutParser shortcutParser)
    {
        ArgumentNullException.ThrowIfNull(shortcutParser);
        WorkspaceRole persistentRole = BuildPersistent();
        return IsIntervention
            ? persistentRole.AsIntervention(shortcutParser.Parse(Shortcut))
            : persistentRole;
    }

    public WorkspaceRole BuildPersistent()
    {
        PlacementPreference placement = new(
            new MonitorTarget(Monitor),
            new LayoutSlotId(Slot),
            Order,
            Orientation,
            Weight);

        WindowMatchCriteria? match = string.IsNullOrWhiteSpace(WindowClass) &&
                                     string.IsNullOrWhiteSpace(TitleContains)
            ? null
            : new WindowMatchCriteria(WindowClass, TitleContains);
        ProgramReference program = new(
            Program.Id,
            Program.DisplayName,
            Program.LaunchTarget,
            Program.Origin,
            Program.LaunchKind,
            Program.ExecutablePath,
            match);

        return new WorkspaceRole(
            Id,
            new WorkspaceRoleName(DisplayName),
            program,
            placement);
    }
}
