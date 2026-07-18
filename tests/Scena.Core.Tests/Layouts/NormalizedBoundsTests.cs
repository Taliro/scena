using Scena.Layouts.Model;

namespace Scena.Core.Tests.Layouts;

public sealed class NormalizedBoundsTests
{
    [Theory]
    [InlineData(0.8, 0, 0.3, 1)]
    [InlineData(0, 0.9, 1, 0.2)]
    [InlineData(0, 0, 0, 1)]
    public void ConstructorRejectsInvalidGeometry(double x, double y, double width, double height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NormalizedBounds(x, y, width, height));
    }
}

