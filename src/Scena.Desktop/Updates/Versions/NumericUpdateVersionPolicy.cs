namespace Scena.Desktop.Updates.Versions;

public sealed class NumericUpdateVersionPolicy : IUpdateVersionPolicy
{
    public bool IsNewer(Version candidate, Version current) => Normalize(candidate) > Normalize(current);

    private static Version Normalize(Version version) => new(
        version.Major,
        version.Minor,
        Math.Max(version.Build, 0),
        Math.Max(version.Revision, 0));
}
