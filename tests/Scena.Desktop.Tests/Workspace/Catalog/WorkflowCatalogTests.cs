using Scena.Desktop.Workspace;
using Scena.Desktop.Workspace.Catalog;
using Scena.Desktop.Tests.Localization;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Repository;

namespace Scena.Desktop.Tests.Workspace.Catalog;

public sealed class WorkflowCatalogTests
{
    [Fact]
    public async Task SelectingAnotherWorkspaceKeepsExactlyOneTabActive()
    {
        Workflow first = Workflow.Create(new WorkflowName("Alpha"));
        Workflow second = Workflow.Create(new WorkflowName("Beta"));
        WorkflowCatalog catalog = new(new InMemoryWorkflowRepository([first, second]), TestTextLocalizer.Instance);
        await catalog.InitializeAsync();

        WorkflowTabViewModel target = catalog.Workflows.Single(tab => tab.Workflow.Id == second.Id);
        await target.SelectCommand.ExecuteAsync(null);

        Assert.Equal(second.Id, catalog.ActiveWorkflow?.Id);
        Assert.Same(target, Assert.Single(catalog.Workflows, tab => tab.IsActive));
        Assert.All(catalog.Workflows.Where(tab => !ReferenceEquals(tab, target)), tab => Assert.False(tab.IsActive));
    }

    [Fact]
    public async Task SelectingTheActiveWorkspaceRestoresItsExclusiveActiveState()
    {
        Workflow first = Workflow.Create(new WorkflowName("Alpha"));
        Workflow second = Workflow.Create(new WorkflowName("Beta"));
        WorkflowCatalog catalog = new(new InMemoryWorkflowRepository([first, second]), TestTextLocalizer.Instance);
        await catalog.InitializeAsync();
        WorkflowTabViewModel active = Assert.Single(catalog.Workflows, tab => tab.IsActive);

        await active.SelectCommand.ExecuteAsync(null);

        Assert.Same(active, Assert.Single(catalog.Workflows, tab => tab.IsActive));
    }

    [Fact]
    public async Task DraftIsAddedOnlyAfterFirstSave()
    {
        Workflow existing = Workflow.Create(new WorkflowName("Alpha"));
        InMemoryWorkflowRepository repository = new([existing]);
        WorkflowCatalog catalog = new(repository, TestTextLocalizer.Instance);
        await catalog.InitializeAsync();

        Workflow draft = catalog.CreateDraft();

        Assert.Single(catalog.Workflows);
        Assert.Equal(existing.Id, catalog.ActiveWorkflow?.Id);
        Assert.DoesNotContain(await repository.ListAsync(), workflow => workflow.Id == draft.Id);

        await catalog.AddAsync(draft);

        Assert.Equal(2, catalog.Workflows.Count);
        Assert.Equal(draft.Id, catalog.ActiveWorkflow?.Id);
        Assert.Contains(await repository.ListAsync(), workflow => workflow.Id == draft.Id);
    }
}
