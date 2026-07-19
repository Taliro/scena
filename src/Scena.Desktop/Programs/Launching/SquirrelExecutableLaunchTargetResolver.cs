namespace Scena.Desktop.Programs.Launching;

public sealed class SquirrelExecutableLaunchTargetResolver : IExecutableLaunchTargetResolver
{
    private const string VersionDirectoryPrefix = "app-";

    public string Resolve(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        string normalized = Path.GetFullPath(target);
        if (File.Exists(normalized) || Directory.Exists(normalized))
        {
            return normalized;
        }

        DirectoryInfo? versionDirectory = new FileInfo(normalized).Directory;
        if (versionDirectory?.Parent is null ||
            !versionDirectory.Name.StartsWith(VersionDirectoryPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return normalized;
        }

        string executableName = Path.GetFileName(normalized);
        return versionDirectory.Parent
            .EnumerateDirectories($"{VersionDirectoryPrefix}*", SearchOption.TopDirectoryOnly)
            .OrderByDescending(directory => directory.LastWriteTimeUtc)
            .Select(directory => Path.Combine(directory.FullName, executableName))
            .FirstOrDefault(File.Exists) ?? normalized;
    }
}
