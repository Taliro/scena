using Scena.Desktop.Updates.Versions;

namespace Scena.Desktop.Tests.Updates.Versions;

public sealed class NumericUpdateVersionPolicyTests
{
    private readonly NumericUpdateVersionPolicy _policy = new();

    [Fact]
    public void DetectsANewerVersion()
    {
        Assert.True(_policy.IsNewer(new Version(1, 2, 4), new Version(1, 2, 3, 0)));
    }

    [Fact]
    public void TreatsMissingRevisionAsZero()
    {
        Assert.False(_policy.IsNewer(new Version(1, 2, 3), new Version(1, 2, 3, 0)));
    }

    [Fact]
    public void RejectsAnOlderVersion()
    {
        Assert.False(_policy.IsNewer(new Version(1, 9, 9), new Version(2, 0, 0)));
    }
}
