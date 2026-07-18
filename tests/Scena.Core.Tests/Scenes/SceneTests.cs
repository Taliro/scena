using Scena.Scenes.Model;

namespace Scena.Core.Tests.Scenes;

public sealed class SceneTests
{
    [Fact]
    public void ConstructorRejectsDuplicateRoleIdentifiers()
    {
        SceneRole first = new(new RoleId("browser"), "Browser", RoleKind.Browser);
        SceneRole duplicate = new(new RoleId("BROWSER"), "Another browser", RoleKind.Browser);

        Assert.Throws<ArgumentException>(() => new Scene(SceneId.New(), "Development", [first, duplicate]));
    }

    [Fact]
    public void RoleIdentifierIsNormalized()
    {
        RoleId identifier = new("  IDE  ");

        Assert.Equal("ide", identifier.Value);
    }
}

