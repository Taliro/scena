using System.Collections.ObjectModel;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Workflows.Model;
using Scena.Desktop.Localization;
using Scena.Workflows.Naming;
using Scena.Workflows.Repository;

namespace Scena.Desktop.Workspace.Catalog;

public sealed class WorkflowCatalog(
    IWorkflowRepository repository,
    ITextLocalizer text,
    IActivityLogger? activity = null) : IWorkflowCatalog
{
    private WorkflowTabViewModel? _activeTab;
    private bool _initialized;

    public event Action<Workflow>? ActiveWorkflowChanged;

    public ObservableCollection<WorkflowTabViewModel> Workflows { get; } = [];

    public Workflow? ActiveWorkflow => _activeTab?.Workflow;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        IReadOnlyList<Workflow> workflows = await repository.ListAsync(cancellationToken);
        if (workflows.Count == 0)
        {
            Workflow initial = Workflow.Create(new WorkflowName(text["DefaultWorkspaceName"]));
            await repository.SaveAsync(initial, cancellationToken);
            workflows = [initial];
        }

        Replace(workflows);
        await SelectAsync(Workflows[0]);
        _initialized = true;
    }

    public Workflow CreateDraft() => Workflow.Create(new WorkflowName(GetAvailableName()));

    public async Task AddAsync(Workflow workflow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        if (Workflows.Any(tab => tab.Workflow.Id == workflow.Id))
        {
            throw new InvalidOperationException(text["WorkspaceAlreadyExists"]);
        }

        EnsureShortcutAvailable(workflow);
        await repository.SaveAsync(workflow, cancellationToken);
        activity?.Record("Create workspace", $"workspace=\"{workflow.Name.Value}\"; id={workflow.Id}.");
        WorkflowTabViewModel tab = CreateTab(workflow);
        Workflows.Add(tab);
        await SelectAsync(tab);
    }

    public async Task SaveActiveAsync(Workflow workflow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        WorkflowTabViewModel activeTab = _activeTab
            ?? throw new InvalidOperationException(text["NoActiveWorkspace"]);
        if (activeTab.Workflow.Id != workflow.Id)
        {
            throw new InvalidOperationException(text["EditedWorkspaceMismatch"]);
        }

        EnsureShortcutAvailable(workflow);

        await repository.SaveAsync(workflow, cancellationToken);
        activity?.Record("Save workspace", $"workspace=\"{workflow.Name.Value}\"; id={workflow.Id}.");
        activeTab.Update(workflow);
        PublishActiveWorkflow(workflow);
    }

    public async Task<bool> DeleteActiveAsync(CancellationToken cancellationToken = default)
    {
        if (_activeTab is null)
        {
            return false;
        }

        WorkflowTabViewModel removed = _activeTab;
        activity?.Record(
            "Delete workspace",
            $"workspace=\"{removed.Workflow.Name.Value}\"; id={removed.Workflow.Id}.");
        await repository.DeleteAsync(removed.Workflow.Id, cancellationToken);
        Workflows.Remove(removed);
        _activeTab = null;

        bool replacementCreated = Workflows.Count == 0;
        WorkflowTabViewModel next;
        if (replacementCreated)
        {
            Workflow replacement = await CreateStoredWorkflowAsync(cancellationToken);
            next = CreateTab(replacement);
            Workflows.Add(next);
        }
        else
        {
            next = Workflows[0];
        }

        await SelectAsync(next);
        return replacementCreated;
    }

    private async Task<Workflow> CreateStoredWorkflowAsync(CancellationToken cancellationToken)
    {
        Workflow workflow = Workflow.Create(new WorkflowName(GetAvailableName()));
        await repository.SaveAsync(workflow, cancellationToken);
        return workflow;
    }

    private void EnsureShortcutAvailable(Workflow workflow)
    {
        if (workflow.Shortcut is not null && Workflows.Any(tab =>
                tab.Workflow.Id != workflow.Id && tab.Workflow.Shortcut == workflow.Shortcut))
        {
            throw new InvalidOperationException(
                text.Format("WorkspaceShortcutConflictFormat", workflow.Shortcut));
        }
    }

    private WorkflowTabViewModel CreateTab(Workflow workflow) => new(workflow, SelectAsync);

    private Task SelectAsync(WorkflowTabViewModel tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (!Workflows.Contains(tab))
        {
            throw new InvalidOperationException(text["WorkspaceNotInCatalog"]);
        }

        _activeTab = tab;
        foreach (WorkflowTabViewModel workflow in Workflows)
        {
            workflow.IsActive = false;
        }

        tab.IsActive = true;

        activity?.Record(
            "Select workspace",
            $"workspace=\"{tab.Workflow.Name.Value}\"; id={tab.Workflow.Id}.");

        PublishActiveWorkflow(tab.Workflow);
        return Task.CompletedTask;
    }

    private void PublishActiveWorkflow(Workflow workflow) => ActiveWorkflowChanged?.Invoke(workflow);

    private string GetAvailableName()
    {
        int suffix = 1;
        string candidate;
        do
        {
            candidate = text.Format("NewSpaceNameFormat", suffix++);
        }
        while (Workflows.Any(workflow =>
                   string.Equals(workflow.Name, candidate, StringComparison.OrdinalIgnoreCase)));

        return candidate;
    }

    private void Replace(IEnumerable<Workflow> workflows)
    {
        Workflows.Clear();
        foreach (Workflow workflow in workflows)
        {
            Workflows.Add(CreateTab(workflow));
        }
    }
}
