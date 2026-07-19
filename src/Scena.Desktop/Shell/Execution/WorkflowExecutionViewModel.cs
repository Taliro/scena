using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.AdaptiveTracking;
using Scena.Desktop.Localization;
using Scena.Desktop.WorkflowExecution;
using Scena.Workflows.Model;

namespace Scena.Desktop.Shell.Execution;

public sealed class WorkflowExecutionViewModel(
    IWorkflowExecutor executor,
    IAdaptiveLayoutTracker adaptiveLayoutTracker,
    ITextLocalizer text) : ObservableObject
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
            throw new InvalidOperationException(text["NoActiveWorkspace"]);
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
                ? text.Format("ExecutionSuccessFormat", result.MovedCount)
                : text.Format(
                    "ExecutionMissingFormat",
                    result.MovedCount,
                    result.MissingCount,
                    string.Join(", ", result.MissingRoles));
            HasResult = true;
        }
        finally
        {
            IsRunning = false;
        }
    }
}
