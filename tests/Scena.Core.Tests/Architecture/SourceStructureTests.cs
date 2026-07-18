using System.Text.RegularExpressions;

namespace Scena.Core.Tests.Architecture;

public sealed partial class SourceStructureTests
{
    private static readonly HashSet<string> ForbiddenFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Application",
        "Domain",
        "Infrastructure",
    };

    [Fact]
    public void FeatureFoldersContainAtMostFiveTopLevelTypes()
    {
        DirectoryInfo root = FindRepositoryRoot();

        string[] violations = EnumerateTrackedDirectories(root)
            .Select(directory => new
            {
                Directory = directory,
                Count = CountTopLevelTypes(directory),
            })
            .Where(item => item.Count > 5)
            .Select(item => $"{Path.GetRelativePath(root.FullName, item.Directory)} ({item.Count})")
            .ToArray();

        Assert.True(violations.Length == 0, $"Folders with more than five top-level types: {string.Join(", ", violations)}");
    }

    [Fact]
    public void ArchitectureDoesNotUseForbiddenLayerFolders()
    {
        DirectoryInfo root = FindRepositoryRoot();
        string[] violations = EnumerateTrackedDirectories(root)
            .Where(directory => ForbiddenFolders.Contains(Path.GetFileName(directory)))
            .Select(directory => Path.GetRelativePath(root.FullName, directory))
            .ToArray();

        Assert.Empty(violations);
    }

    private static IEnumerable<string> EnumerateTrackedDirectories(DirectoryInfo root)
    {
        foreach (string area in new[] { "src", "tests" })
        {
            string areaRoot = Path.Combine(root.FullName, area);
            yield return areaRoot;

            foreach (string directory in Directory.EnumerateDirectories(areaRoot, "*", SearchOption.AllDirectories)
                         .Where(IsTrackedDirectory))
            {
                yield return directory;
            }
        }
    }

    private static int CountTopLevelTypes(string directory) =>
        Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)
            .Where(file => Path.GetExtension(file) is ".cs" or ".rs")
            .Sum(file => File.ReadLines(file).Count(line => IsTopLevelType(line, Path.GetExtension(file))));

    private static bool IsTopLevelType(string line, string extension) => extension switch
    {
        ".cs" => CsharpTypeDeclaration().IsMatch(line),
        ".rs" => RustTypeDeclaration().IsMatch(line),
        _ => false,
    };

    private static bool IsTrackedDirectory(string directory) =>
        !directory.Split(Path.DirectorySeparatorChar)
            .Any(part => part is "bin" or "obj" or "target");

    [GeneratedRegex(
        @"^(?:(?:public|internal|file|sealed|static|abstract|readonly|partial|unsafe)\s+)*(?:class|record(?:\s+(?:struct|class))?|struct|interface|enum)\s+\w+",
        RegexOptions.CultureInvariant)]
    private static partial Regex CsharpTypeDeclaration();

    [GeneratedRegex(
        @"^(?:pub(?:\([^)]*\))?\s+)?(?:struct|enum|trait)\s+\w+",
        RegexOptions.CultureInvariant)]
    private static partial Regex RustTypeDeclaration();

    private static DirectoryInfo FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Scena.slnx")))
        {
            directory = directory.Parent;
        }

        return directory ?? throw new DirectoryNotFoundException("Could not find the Scena repository root.");
    }
}
