using CommunityToolkit.Mvvm.ComponentModel;
using System.Diagnostics;
using Scena.Desktop.AdaptiveTracking;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Localization;
using Scena.Desktop.WorkspaceExecution;
using Scena.Desktop.WorkspaceExecution.Transitions;
using Scena.Workspaces.Model;

namespace Scena.Desktop.Shell.Execution;

public sealed class WorkspaceExecutionViewModel(
    IWorkspaceExecutor executor,
    IWorkspaceWindowTransition windowTransition,
    IAdaptiveLayoutTracker adaptiveLayoutTracker,
    ITextLocalizer text,
    IDiagnosticLogger log,
    IActivityLogger activity) : ObservableObject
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

    public async Task ApplyAsync(Workspace? workspace, CancellationToken cancellationToken = default)
    {
        if (workspace is null)
        {
            throw new InvalidOperationException(text["NoActiveWorkspace"]);
        }

        if (IsRunning)
        {
            return;
        }

        IsRunning = true;
        HasResult = false;
        activity.Record(
            "Apply workspace",
            $"workspace=\"{workspace.Name.Value}\"; roles={workspace.Roles.Count}; id={workspace.Id}.");
        log.Info(
            $"Workspace application requested. Name=\"{workspace.Name.Value}\"; " +
            $"id={workspace.Id}; roles={workspace.Roles.Count}.");
        Stopwatch duration = Stopwatch.StartNew();
        try
        {
            await windowTransition.PrepareAsync(workspace.Id, cancellationToken);
            WorkspaceExecutionResult result = await executor.ApplyAsync(workspace, cancellationToken);
            if (result.AppliedTargets.Count > 0)
            {
                await windowTransition.SwitchAsync(workspace.Id, result.AppliedTargets, cancellationToken);
            }
            else
            {
                await windowTransition.CancelPreparationAsync(cancellationToken);
            }
            adaptiveLayoutTracker.Update(result.AppliedTargets);
            Message = result.MissingCount == 0
                ? text.Format("ExecutionSuccessFormat", result.MovedCount)
                : text.Format(
                    "ExecutionMissingFormat",
                    result.MovedCount,
                    result.MissingCount,
                    string.Join(", ", result.MissingRoles));
            HasResult = true;
            log.Info(
                $"Workspace application completed. Name=\"{workspace.Name.Value}\"; " +
                $"moved={result.MovedCount}; missing={result.MissingCount}; " +
                $"durationMs={duration.ElapsedMilliseconds}; " +
                $"handles=[{string.Join(", ", result.AppliedTargets.Select(target => target.Handle))}].");
            activity.Record(
                "Workspace applied",
                $"workspace=\"{workspace.Name.Value}\"; moved={result.MovedCount}; missing={result.MissingCount}.");
        }
        catch (Exception error)
        {
            await windowTransition.CancelPreparationAsync(CancellationToken.None);
            log.Failure($"Workspace application failed. Name=\"{workspace.Name.Value}\".", error);
            activity.Record(
                "Workspace application failed",
                $"workspace=\"{workspace.Name.Value}\"; error=\"{error.Message}\".");
            throw;
        }
        finally
        {
            IsRunning = false;
        }
    }
}
