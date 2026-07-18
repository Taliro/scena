using Scena.Workflows.Identity;
using Scena.Workflows.Interventions;
using Scena.Workflows.Matching;
using Scena.Workflows.Model;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;
using Scena.Workflows.Programs;
using Scena.Workflows.Repository.Errors;
using Scena.Workflows.Repository.Json;

namespace Scena.Core.Tests.Workflows;

public sealed class JsonWorkflowRepositoryTests : IDisposable
{
    private readonly string _directory;
    private readonly string _filePath;

    public JsonWorkflowRepositoryTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "Scena.Core.Tests", Guid.NewGuid().ToString("N"));
        _filePath = Path.Combine(_directory, "workflows.json");
    }

    [Fact]
    public async Task RoundTripPreservesCompleteWorkflowDefinition()
    {
        Workflow expected = CreateCompleteWorkflow();
        using (JsonWorkflowRepository repository = new(_filePath))
        {
            await repository.SaveAsync(expected);
        }

        string document = await File.ReadAllTextAsync(_filePath);
        Assert.Contains("\"schemaVersion\": 1", document, StringComparison.Ordinal);
        Assert.Contains("\n  \"workflows\"", document, StringComparison.Ordinal);

        using JsonWorkflowRepository reopenedRepository = new(_filePath);
        Workflow? actual = await reopenedRepository.FindAsync(expected.Id);

        Assert.NotNull(actual);
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal("Focused development", actual.Name.Value);
        Assert.Equal("Ctrl+Shift+W", actual.Shortcut!.ToString());

        WorkflowRole role = Assert.Single(actual.Roles);
        Assert.Equal(new WorkflowRoleId(new Guid("024b8bbb-24f1-4fed-a8ab-b9433abc771b")), role.Id);
        Assert.Equal("Knowledge base", role.Name.Value);
        Assert.Equal(new ProgramId("obsidian"), role.Program.Id);
        Assert.Equal("Obsidian", role.Program.DisplayName);
        Assert.Equal(@"C:\Programs\Obsidian\Obsidian.exe", role.Program.LaunchTarget);
        Assert.Equal(ProgramOrigin.Installed, role.Program.Origin);
        Assert.Equal(ProgramLaunchKind.Executable, role.Program.LaunchKind);
        Assert.Equal(@"C:\Programs\Obsidian\Obsidian.exe", role.Program.ExecutablePath);
        Assert.Equal("Chrome_WidgetWin_1", role.Program.WindowMatch!.WindowClass);
        Assert.Equal("Scena Vault", role.Program.WindowMatch.TitleContains);
        Assert.Equal("display-2", role.Placement.Monitor.Value);
        Assert.Equal("reference", role.Placement.Slot.Value);
        Assert.Equal(3, role.Placement.Order);
        Assert.Equal(SplitOrientation.Vertical, role.Placement.Orientation);
        Assert.Equal(1.75D, role.Placement.Weight);
        Assert.Equal(ShortcutModifiers.Control | ShortcutModifiers.Alt, role.Intervention!.Shortcut.Modifiers);
        Assert.Equal("O", role.Intervention.Shortcut.Key);
        Assert.Empty(Directory.EnumerateFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task SaveAsyncUpdatesExistingWorkflowWithoutDuplicatingIt()
    {
        Workflow original = Workflow.Create(new WorkflowName("Original"));
        using (JsonWorkflowRepository repository = new(_filePath))
        {
            await repository.SaveAsync(original);
            await repository.SaveAsync(original.Rename(new WorkflowName("Updated")));
        }

        using JsonWorkflowRepository reopenedRepository = new(_filePath);
        Workflow saved = Assert.Single(await reopenedRepository.ListAsync());

        Assert.Equal(original.Id, saved.Id);
        Assert.Equal("Updated", saved.Name.Value);
    }

    [Fact]
    public async Task DeleteAsyncPersistsRemoval()
    {
        Workflow removed = Workflow.Create(new WorkflowName("Removed"));
        Workflow retained = Workflow.Create(new WorkflowName("Retained"));
        using (JsonWorkflowRepository repository = new(_filePath))
        {
            await repository.SaveAsync(removed);
            await repository.SaveAsync(retained);

            Assert.True(await repository.DeleteAsync(removed.Id));
            Assert.False(await repository.DeleteAsync(removed.Id));
        }

        using JsonWorkflowRepository reopenedRepository = new(_filePath);
        Workflow remaining = Assert.Single(await reopenedRepository.ListAsync());

        Assert.Equal(retained.Id, remaining.Id);
    }

    [Fact]
    public async Task CorruptDocumentIsReportedAndNeverOverwritten()
    {
        const string CorruptDocument = "{\"schemaVersion\":1,\"workflows\":[";
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(_filePath, CorruptDocument);
        using JsonWorkflowRepository repository = new(_filePath);

        WorkflowPersistenceException error = await Assert.ThrowsAsync<WorkflowPersistenceException>(async () =>
            await repository.SaveAsync(Workflow.Create(new WorkflowName("Must not be written"))));

        Assert.Equal(Path.GetFullPath(_filePath), error.FilePath);
        Assert.Equal(CorruptDocument, await File.ReadAllTextAsync(_filePath));
    }

    [Fact]
    public async Task ConcurrentSavesAreSerializedWithoutLosingWorkflows()
    {
        Workflow[] workflows = Enumerable.Range(1, 12)
            .Select(index => Workflow.Create(new WorkflowName($"Workflow {index:D2}")))
            .ToArray();
        using (JsonWorkflowRepository repository = new(_filePath))
        {
            await Task.WhenAll(workflows.Select(workflow => repository.SaveAsync(workflow).AsTask()));
        }

        using JsonWorkflowRepository reopenedRepository = new(_filePath);
        Assert.Equal(workflows.Length, (await reopenedRepository.ListAsync()).Count);
    }

    [Fact]
    public async Task CancelledSaveLeavesStorageUntouched()
    {
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();
        using JsonWorkflowRepository repository = new(_filePath);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await repository.SaveAsync(
                Workflow.Create(new WorkflowName("Cancelled")),
                cancellation.Token));

        Assert.False(File.Exists(_filePath));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    private static Workflow CreateCompleteWorkflow()
    {
        ProgramReference program = new(
            new ProgramId("obsidian"),
            "Obsidian",
            @"C:\Programs\Obsidian\Obsidian.exe",
            ProgramOrigin.Installed,
            ProgramLaunchKind.Executable,
            @"C:\Programs\Obsidian\Obsidian.exe",
            new WindowMatchCriteria("Chrome_WidgetWin_1", "Scena Vault"));
        PlacementPreference placement = new(
            new MonitorTarget("display-2"),
            new LayoutSlotId("reference"),
            3,
            SplitOrientation.Vertical,
            1.75D);
        WorkflowRole role = new(
            new WorkflowRoleId(new Guid("024b8bbb-24f1-4fed-a8ab-b9433abc771b")),
            new WorkflowRoleName("Knowledge base"),
            program,
            placement,
            new InterventionSettings(
                new KeyboardShortcut(ShortcutModifiers.Control | ShortcutModifiers.Alt, "O")));

        return new Workflow(
            new WorkflowId(new Guid("45a2ec85-719f-44ac-811b-7764a45f2162")),
            new WorkflowName("Focused development"),
            [role],
            new KeyboardShortcut(ShortcutModifiers.Control | ShortcutModifiers.Shift, "W"));
    }
}
