using System.Text.Json;
using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;
using Scena.Scenes.Model;

namespace Scena.Core.Tests.Layouts.Splits;

public sealed class AdaptiveSplitLayoutTests
{
    [Fact]
    public void CreateEqualKeepsThreePaneTotalExactlyNormalized()
    {
        AdaptiveSplitLayout layout = AdaptiveSplitLayout.CreateEqual(
            MonitorSlot.Primary,
            SplitOrientation.Horizontal,
            [new RoleId("ide"), new RoleId("browser"), new RoleId("notes")]);

        Assert.Equal(1m, layout.Panes.Sum(pane => pane.Extent));
        Assert.Equal(3, layout.Panes.Count);
    }

    [Fact]
    public void ConstructorRejectsDuplicateRoles()
    {
        RoleId roleId = new("ide");

        Assert.Throws<ArgumentException>(() => new AdaptiveSplitLayout(
            MonitorSlot.Primary,
            SplitOrientation.Horizontal,
            [new SplitPane(roleId, 0.5m), new SplitPane(roleId, 0.5m)]));
    }

    [Fact]
    public void ConstructorRejectsNonNormalizedExtents()
    {
        Assert.Throws<ArgumentException>(() => new AdaptiveSplitLayout(
            MonitorSlot.Primary,
            SplitOrientation.Horizontal,
            [new SplitPane(new RoleId("ide"), 0.4m), new SplitPane(new RoleId("browser"), 0.5m)]));
    }

    [Fact]
    public void LayoutRoundTripsThroughJsonWithoutLosingExtents()
    {
        AdaptiveSplitLayout expected = AdaptiveSplitLayout.CreateEqual(
            MonitorSlot.Secondary,
            SplitOrientation.Vertical,
            [new RoleId("ide"), new RoleId("browser"), new RoleId("notes")]);

        string json = JsonSerializer.Serialize(expected);
        AdaptiveSplitLayout? actual = JsonSerializer.Deserialize<AdaptiveSplitLayout>(json);

        Assert.NotNull(actual);
        Assert.Equal(expected.Monitor, actual.Monitor);
        Assert.Equal(expected.Orientation, actual.Orientation);
        Assert.Equal(expected.Panes, actual.Panes);
        Assert.Equal(1m, actual.Panes.Sum(pane => pane.Extent));
    }
}
