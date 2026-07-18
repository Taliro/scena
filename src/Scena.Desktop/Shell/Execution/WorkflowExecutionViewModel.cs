using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.AdaptiveTracking;
using Scena.Desktop.WorkflowExecution;
using Scena.Workflows.Model;

namespace Scena.Desktop.Shell.Execution;

public sealed class WorkflowExecutionViewModel(
    IWorkflowExecutor executor,
    IAdaptiveLayoutTracker adaptiveLayoutTracker) : ObservableObject
{
    private bool _isRunning;
    private bool _hasResult;
    private string? _message;

    public bool IsRunning
    {
        get => _isRunning;
        private set => SetProperty(ref _isRunning, value);
    }

    public bool HasResult
    {
        get => _hasResult;
        private set => SetProperty(ref _hasResult, value);
    }

    public string? Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public async Task ApplyAsync(Workflow? workflow, CancellationToken cancellationToken = default)
    {
        if (workflow is null)
        {
            throw new InvalidOperationException("Aucun workspace n’est actif.");
        }

        if (IsRunning)
        {
            return;
        }

        IsRunning = true;
        HasResult = false;
        try
        {
            WorkflowExecutionResult result = await executor.ApplyAsync(workflow, cancellationToken);
            adaptiveLayoutTracker.Update(result.AppliedTargets);
            Message = result.MissingCount == 0
                ? $"{result.MovedCount} fenêtre{(result.MovedCount > 1 ? "s" : string.Empty)} agencée{(result.MovedCount > 1 ? "s" : string.Empty)}."
                : $"{result.MovedCount} agencée{(result.MovedCount > 1 ? "s" : string.Empty)}, " +
                  $"{result.MissingCount} introuvable{(result.MissingCount > 1 ? "s" : string.Empty)} : " +
                  string.Join(", ", result.MissingRoles);
            HasResult = true;
        }
        finally
        {
            IsRunning = false;
        }
    }
}
