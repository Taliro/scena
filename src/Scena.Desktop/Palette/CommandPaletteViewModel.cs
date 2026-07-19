using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Discovery;
using Scena.Desktop.Interventions.Coordination;
using Scena.Desktop.Localization;
using Scena.Desktop.Shell.Windowing;
using Scena.Desktop.Workspace;
using Scena.Workflows.Model;

namespace Scena.Desktop.Palette;

public sealed class CommandPaletteViewModel : ObservableObject, IDisposable
{
    private readonly IObservedWindowSource _windowSource;
    private readonly WorkflowWorkspaceViewModel _workspace;
    private readonly IInterventionCoordinator _interventionCoordinator;
    private readonly IWindowCursorPositioner _cursorPositioner;
    private readonly ITextLocalizer _text;
    private string _query = string.Empty;
    private bool _isOpen;
    private PaletteItemViewModel? _selectedResult;
    private string? _errorMessage;

    public CommandPaletteViewModel(
        IObservedWindowSource windowSource,
        WorkflowWorkspaceViewModel workspace,
        IInterventionCoordinator interventionCoordinator,
        IWindowCursorPositioner cursorPositioner,
        ITextLocalizer text)
    {
        _windowSource = windowSource;
        _workspace = workspace;
        _interventionCoordinator = interventionCoordinator;
        _cursorPositioner = cursorPositioner;
        _text = text;
        _windowSource.WindowActivated += OnWindowActivated;
        _workspace.ActiveWorkflowChanged += OnActiveWorkflowChanged;
    }

    public ObservableCollection<PaletteItemViewModel> Results { get; } = [];

    public string Query
    {
        get => _query;
        set
        {
            if (SetProperty(ref _query, value))
            {
                ApplyFilter();
            }
        }
    }

    public bool IsOpen
    {
        get => _isOpen;
        private set => SetProperty(ref _isOpen, value);
    }

    public PaletteItemViewModel? SelectedResult
    {
        get => _selectedResult;
        set => SetProperty(ref _selectedResult, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public async Task ToggleAsync(CancellationToken cancellationToken = default)
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        await OpenAsync(cancellationToken);
    }

    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;
        ErrorMessage = null;
        await _windowSource.RefreshAsync(cancellationToken);
        ApplyFilter();
    }

    public void Close()
    {
        IsOpen = false;
        Query = string.Empty;
        ErrorMessage = null;
    }

    public async Task ActivateFirstAsync()
    {
        SelectedResult = Results.FirstOrDefault();
        await ActivateSelectedAsync();
    }

    public async Task ActivateSelectedAsync()
    {
        if (SelectedResult is null)
        {
            return;
        }

        await SelectedResult.ActivateCommand.ExecuteAsync(null);
    }

    public void MoveSelection(int delta)
    {
        if (Results.Count == 0 || delta == 0)
        {
            return;
        }

        int currentIndex = SelectedResult is null ? -1 : Results.IndexOf(SelectedResult);
        int nextIndex = Math.Clamp(currentIndex + delta, 0, Results.Count - 1);
        SelectedResult = Results[nextIndex];
    }

    public void Dispose()
    {
        _windowSource.WindowActivated -= OnWindowActivated;
        _workspace.ActiveWorkflowChanged -= OnActiveWorkflowChanged;
        GC.SuppressFinalize(this);
    }

    private void ApplyFilter()
    {
        IEnumerable<PaletteItemViewModel> matches = CreateItems();
        if (!string.IsNullOrWhiteSpace(Query))
        {
            matches = matches.Where(item =>
                item.Name.Contains(Query, StringComparison.OrdinalIgnoreCase) ||
                item.Subtitle.Contains(Query, StringComparison.OrdinalIgnoreCase));
        }

        Results.Clear();
        foreach (PaletteItemViewModel match in matches)
        {
            Results.Add(match);
        }

        SelectedResult = Results.FirstOrDefault();
    }

    private void OnWindowActivated(object? sender, EventArgs args)
    {
        Close();
    }

    private void OnActiveWorkflowChanged(Workflow workflow)
    {
        _ = workflow;
        if (IsOpen)
        {
            ApplyFilter();
        }
    }

    private IEnumerable<PaletteItemViewModel> CreateItems()
    {
        foreach (WorkflowInterventionViewModel intervention in _workspace.Interventions)
        {
            yield return new PaletteItemViewModel(
                intervention.Name,
                _text["PaletteIntervention"],
                intervention.Shortcut,
                () => ExecuteAndCloseAsync(() => _interventionCoordinator.ToggleAsync(intervention.Role)),
                intervention.Icon);
        }

        foreach (WorkflowTabViewModel workflow in _workspace.Workflows)
        {
            yield return new PaletteItemViewModel(
                workflow.Name,
                _text["PaletteWorkspace"],
                string.Empty,
                () => ExecuteAndCloseAsync(() => workflow.SelectCommand.ExecuteAsync(null)));
        }

        foreach (ObservedWindowViewModel window in _windowSource.AvailableWindows)
        {
            yield return new PaletteItemViewModel(
                window.Title,
                window.Subtitle,
                string.Empty,
                () => ExecuteAndCloseAsync(() => ActivateWindowAsync(window)),
                window.Icon);
        }
    }

    private async Task ActivateWindowAsync(ObservedWindowViewModel window)
    {
        await window.ActivateCommand.ExecuteAsync(null);
        _cursorPositioner.MoveToCenter(window.Handle);
    }

    private async Task ExecuteAndCloseAsync(Func<Task> action)
    {
        try
        {
            await action();
            Close();
        }
        catch (Exception error)
        {
            ErrorMessage = error.Message;
        }
    }
}
