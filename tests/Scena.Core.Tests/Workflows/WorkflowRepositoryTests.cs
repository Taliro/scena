using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Repository;

namespace Scena.Core.Tests.Workflows;

public sealed class WorkflowRepositoryTests
{
    [Fact]
    public async Task SaveAsyncCreatesAndUpdatesAWorkflow()
    {
        InMemoryWorkflowRepository repository = new();
        Workflow workflow = Workflow.Create(new WorkflowName("Original"));

        await repository.SaveAsync(workflow);
        await repository.SaveAsync(workflow.Rename(new WorkflowName("Renamed")));

        Workflow? saved = await repository.FindAsync(workflow.Id);
        Assert.NotNull(saved);
        Assert.Equal("Renamed", saved.Name.Value);
        Assert.Single(await repository.ListAsync());
    }

    [Fact]
    public async Task DeleteAsyncRemovesAnExistingWorkflow()
    {
        Workflow workflow = Workflow.Create(new WorkflowName("Disposable"));
        InMemoryWorkflowRepository repository = new([workflow]);

        bool deleted = await repository.DeleteAsync(workflow.Id);

        Assert.True(deleted);
        Assert.Null(await repository.FindAsync(workflow.Id));
    }

    [Fact]
    public async Task OperationsHonorCancellation()
    {
        InMemoryWorkflowRepository repository = new();
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await repository.ListAsync(cancellation.Token));
    }
}
