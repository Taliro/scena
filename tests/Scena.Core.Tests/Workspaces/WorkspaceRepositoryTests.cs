using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Repository;

namespace Scena.Core.Tests.Workspaces;

public sealed class WorkspaceRepositoryTests
{
    [Fact]
    public async Task SaveAsyncCreatesAndUpdatesAWorkspace()
    {
        InMemoryWorkspaceRepository repository = new();
        Workspace workspace = Workspace.Create(new WorkspaceName("Original"));

        await repository.SaveAsync(workspace);
        await repository.SaveAsync(workspace.Rename(new WorkspaceName("Renamed")));

        Workspace? saved = await repository.FindAsync(workspace.Id);
        Assert.NotNull(saved);
        Assert.Equal("Renamed", saved.Name.Value);
        Assert.Single(await repository.ListAsync());
    }

    [Fact]
    public async Task DeleteAsyncRemovesAnExistingWorkspace()
    {
        Workspace workspace = Workspace.Create(new WorkspaceName("Disposable"));
        InMemoryWorkspaceRepository repository = new([workspace]);

        bool deleted = await repository.DeleteAsync(workspace.Id);

        Assert.True(deleted);
        Assert.Null(await repository.FindAsync(workspace.Id));
    }

    [Fact]
    public async Task OperationsHonorCancellation()
    {
        InMemoryWorkspaceRepository repository = new();
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.ListAsync(cancellation.Token));
    }
}
