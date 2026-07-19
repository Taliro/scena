using Scena.Workspaces.Identity;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;
using Scena.Workspaces.Programs;
using Scena.Workspaces.Repository.Errors;
using Scena.Workspaces.Repository.Json;

namespace Scena.Core.Tests.Workspaces;

public sealed class JsonWorkspaceRepositoryTests : IDisposable
{
    private readonly string _directory;
    private readonly string _filePath;

    public JsonWorkspaceRepositoryTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "Scena.Core.Tests", Guid.NewGuid().ToString("N"));
        _filePath = Path.Combine(_directory, "workspaces.json");
    }

    [Fact]
    public async Task RoundTripPreservesCompleteWorkspaceDefinition()
    {
        Workspace expected = CreateCompleteWorkspace();
        using (JsonWorkspaceRepository repository = new(_filePath))
        {
            await repository.SaveAsync(expected);
        }

        string document = await File.ReadAllTextAsync(_filePath);
        Assert.Contains("\"schemaVersion\": 1", document, StringComparison.Ordinal);
        Assert.Contains("\n  \"workspaces\"", document, StringComparison.Ordinal);

        using JsonWorkspaceRepository reopenedRepository = new(_filePath);
        Workspace? actual = await reopenedRepository.FindAsync(expected.Id);

        Assert.NotNull(actual);
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal("Focused development", actual.Name.Value);
        Assert.Equal("Ctrl+Shift+W", actual.Shortcut!.ToString());

        WorkspaceRole role = Assert.Single(actual.Roles);
        Assert.Equal(new WorkspaceRoleId(new Guid("024b8bbb-24f1-4fed-a8ab-b9433abc771b")), role.Id);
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
    public async Task SaveAsyncUpdatesExistingWorkspaceWithoutDuplicatingIt()
    {
        Workspace original = Workspace.Create(new WorkspaceName("Original"));
        using (JsonWorkspaceRepository repository = new(_filePath))
        {
            await repository.SaveAsync(original);
            await repository.SaveAsync(original.Rename(new WorkspaceName("Updated")));
        }

        using JsonWorkspaceRepository reopenedRepository = new(_filePath);
        Workspace saved = Assert.Single(await reopenedRepository.ListAsync());

        Assert.Equal(original.Id, saved.Id);
        Assert.Equal("Updated", saved.Name.Value);
    }

    [Fact]
    public async Task DeleteAsyncPersistsRemoval()
    {
        Workspace removed = Workspace.Create(new WorkspaceName("Removed"));
        Workspace retained = Workspace.Create(new WorkspaceName("Retained"));
        using (JsonWorkspaceRepository repository = new(_filePath))
        {
            await repository.SaveAsync(removed);
            await repository.SaveAsync(retained);

            Assert.True(await repository.DeleteAsync(removed.Id));
            Assert.False(await repository.DeleteAsync(removed.Id));
        }

        using JsonWorkspaceRepository reopenedRepository = new(_filePath);
        Workspace remaining = Assert.Single(await reopenedRepository.ListAsync());

        Assert.Equal(retained.Id, remaining.Id);
    }

    [Fact]
    public async Task CorruptDocumentIsReportedAndNeverOverwritten()
    {
        const string CorruptDocument = "{\"schemaVersion\":1,\"workspaces\":[";
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(_filePath, CorruptDocument);
        using JsonWorkspaceRepository repository = new(_filePath);

        WorkspacePersistenceException error = await Assert.ThrowsAsync<WorkspacePersistenceException>(async () =>
            await repository.SaveAsync(Workspace.Create(new WorkspaceName("Must not be written"))));

        Assert.Equal(Path.GetFullPath(_filePath), error.FilePath);
        Assert.Equal(CorruptDocument, await File.ReadAllTextAsync(_filePath));
    }

    [Fact]
    public async Task ConcurrentSavesAreSerializedWithoutLosingWorkspaces()
    {
        Workspace[] workspaces = Enumerable.Range(1, 12)
            .Select(index => Workspace.Create(new WorkspaceName($"Workspace {index:D2}")))
            .ToArray();
        using (JsonWorkspaceRepository repository = new(_filePath))
        {
            await Task.WhenAll(workspaces.Select(workspace => repository.SaveAsync(workspace).AsTask()));
        }

        using JsonWorkspaceRepository reopenedRepository = new(_filePath);
        Assert.Equal(workspaces.Length, (await reopenedRepository.ListAsync()).Count);
    }

    [Fact]
    public async Task CancelledSaveLeavesStorageUntouched()
    {
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();
        using JsonWorkspaceRepository repository = new(_filePath);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await repository.SaveAsync(
                Workspace.Create(new WorkspaceName("Cancelled")),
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

    private static Workspace CreateCompleteWorkspace()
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
        WorkspaceRole role = new(
            new WorkspaceRoleId(new Guid("024b8bbb-24f1-4fed-a8ab-b9433abc771b")),
            new WorkspaceRoleName("Knowledge base"),
            program,
            placement,
            new InterventionSettings(
                new KeyboardShortcut(ShortcutModifiers.Control | ShortcutModifiers.Alt, "O")));

        return new Workspace(
            new WorkspaceId(new Guid("45a2ec85-719f-44ac-811b-7764a45f2162")),
            new WorkspaceName("Focused development"),
            [role],
            new KeyboardShortcut(ShortcutModifiers.Control | ShortcutModifiers.Shift, "W"));
    }
}
