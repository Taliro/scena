using Scena.Desktop.Programs.Launching;

namespace Scena.Desktop.Tests.Programs.Launching;

public sealed class SquirrelExecutableLaunchTargetResolverTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        $"scena-squirrel-{Guid.NewGuid():N}");

    [Fact]
    public void ResolvesTheExecutableFromTheCurrentSquirrelVersion()
    {
        string stale = Path.Combine(_root, "app-1.0.1", "Discord.exe");
        string current = Path.Combine(_root, "app-1.0.2", "Discord.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(current)!);
        File.WriteAllText(current, string.Empty);
        SquirrelExecutableLaunchTargetResolver resolver = new();

        string resolved = resolver.Resolve(stale);

        Assert.Equal(current, resolved);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }

        GC.SuppressFinalize(this);
    }
}
