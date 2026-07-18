using System.Collections.ObjectModel;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Repository;

namespace Scena.Desktop.Workspace.Catalog;

public sealed class WorkflowCatalog(IWorkflowRepository repository) : IWorkflowCatalog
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
            Workflow initial = Workflow.Create(new WorkflowName("Mon workspace"));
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
            throw new InvalidOperationException("Ce workspace existe déjà dans le catalogue.");
        }

        EnsureShortcutAvailable(workflow);
        await repository.SaveAsync(workflow, cancellationToken);
        WorkflowTabViewModel tab = CreateTab(workflow);
        Workflows.Add(tab);
        await SelectAsync(tab);
    }

    public async Task SaveActiveAsync(Workflow workflow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workflow);
        WorkflowTabViewModel activeTab = _activeTab
            ?? throw new InvalidOperationException("Aucun workspace n'est actif.");
        if (activeTab.Workflow.Id != workflow.Id)
        {
            throw new InvalidOperationException("Le workspace édité ne correspond pas au workspace actif.");
        }

        EnsureShortcutAvailable(workflow);

        await repository.SaveAsync(workflow, cancellationToken);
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
                $"Le raccourci « {workflow.Shortcut} » est déjà utilisé par un autre workspace.");
        }
    }

    private WorkflowTabViewModel CreateTab(Workflow workflow) => new(workflow, SelectAsync);

    private Task SelectAsync(WorkflowTabViewModel tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        if (!Workflows.Contains(tab))
        {
            throw new InvalidOperationException("Le workspace sélectionné n'appartient pas au catalogue.");
        }

        _activeTab = tab;
        foreach (WorkflowTabViewModel workflow in Workflows)
        {
            workflow.IsActive = false;
        }

        tab.IsActive = true;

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
            candidate = $"Nouvel espace {suffix++}";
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
