using Scena.Desktop.Workspaces;
using Scena.Desktop.Workspaces.Catalog;
using Scena.Desktop.Tests.Localization;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Repository;

namespace Scena.Desktop.Tests.Workspaces.Catalog;

public sealed class WorkspaceCatalogTests
{
    [Fact]
    public async Task SelectingAnotherWorkspaceKeepsExactlyOneTabActive()
    {
        Workspace first = Workspace.Create(new WorkspaceName("Alpha"));
        Workspace second = Workspace.Create(new WorkspaceName("Beta"));
        WorkspaceCatalog catalog = new(new InMemoryWorkspaceRepository([first, second]), TestTextLocalizer.Instance);
        await catalog.InitializeAsync();

        WorkspaceTabViewModel target = catalog.Workspaces.Single(tab => tab.Workspace.Id == second.Id);
        await target.SelectCommand.ExecuteAsync(null);

        Assert.Equal(second.Id, catalog.ActiveWorkspace?.Id);
        Assert.Same(target, Assert.Single(catalog.Workspaces, tab => tab.IsActive));
        Assert.All(catalog.Workspaces.Where(tab => !ReferenceEquals(tab, target)), tab => Assert.False(tab.IsActive));
    }

    [Fact]
    public async Task SelectingTheActiveWorkspaceRestoresItsExclusiveActiveState()
    {
        Workspace first = Workspace.Create(new WorkspaceName("Alpha"));
        Workspace second = Workspace.Create(new WorkspaceName("Beta"));
        WorkspaceCatalog catalog = new(new InMemoryWorkspaceRepository([first, second]), TestTextLocalizer.Instance);
        await catalog.InitializeAsync();
        WorkspaceTabViewModel active = Assert.Single(catalog.Workspaces, tab => tab.IsActive);

        await active.SelectCommand.ExecuteAsync(null);

        Assert.Same(active, Assert.Single(catalog.Workspaces, tab => tab.IsActive));
    }

    [Fact]
    public async Task DraftIsAddedOnlyAfterFirstSave()
    {
        Workspace existing = Workspace.Create(new WorkspaceName("Alpha"));
        InMemoryWorkspaceRepository repository = new([existing]);
        WorkspaceCatalog catalog = new(repository, TestTextLocalizer.Instance);
        await catalog.InitializeAsync();

        Workspace draft = catalog.CreateDraft();

        Assert.Single(catalog.Workspaces);
        Assert.Equal(existing.Id, catalog.ActiveWorkspace?.Id);
        Assert.DoesNotContain(await repository.ListAsync(), workspace => workspace.Id == draft.Id);

        await catalog.AddAsync(draft);

        Assert.Equal(2, catalog.Workspaces.Count);
        Assert.Equal(draft.Id, catalog.ActiveWorkspace?.Id);
        Assert.Contains(await repository.ListAsync(), workspace => workspace.Id == draft.Id);
    }
}
