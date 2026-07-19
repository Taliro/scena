using Scena.Workspaces.Repository.Paths;

namespace Scena.Core.Tests.Workspaces;

public sealed class LegacyWorkspaceStorageMigratorTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"scena-migration-{Guid.NewGuid():N}");

    [Fact]
    public void MigratesThePreviousCollectionAndFileNameWithoutRemovingTheSource()
    {
        Directory.CreateDirectory(_directory);
        string source = Path.Combine(_directory, string.Concat("work", "flows.json"));
        string destination = Path.Combine(_directory, "workspaces.json");
        File.WriteAllText(source, "{\"schemaVersion\":1,\"work" + "flows\":[]}");

        LegacyWorkspaceStorageMigrator.Migrate(destination);

        string migrated = File.ReadAllText(destination);
        Assert.Contains("\"workspaces\"", migrated, StringComparison.Ordinal);
        Assert.True(File.Exists(source));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }

        GC.SuppressFinalize(this);
    }
}
