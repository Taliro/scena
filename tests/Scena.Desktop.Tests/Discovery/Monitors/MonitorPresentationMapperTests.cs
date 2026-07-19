using Scena.AgentControl.Snapshots;
using Scena.Desktop.Discovery.Monitors;
using Scena.Desktop.Tests.Localization;

namespace Scena.Desktop.Tests.Discovery.Monitors;

public sealed class MonitorPresentationMapperTests
{
    [Fact]
    public void MapsOnlyTheScreensReportedByWindowsAndPutsThePrimaryFirst()
    {
        MonitorSnapshot[] snapshots =
        [
            Monitor("secondary-id", @"\.\DISPLAY2", 1920, isPrimary: false),
            Monitor("primary-id", @"\.\DISPLAY1", 0, isPrimary: true),
        ];

        IReadOnlyList<ObservedMonitorViewModel> monitors = new MonitorPresentationMapper(TestTextLocalizer.Instance).Map(snapshots);

        Assert.Equal(2, monitors.Count);
        Assert.Equal("primary-id", monitors[0].Id);
        Assert.Equal("Écran principal · DISPLAY1", monitors[0].DisplayName);
        Assert.Equal("secondary-id", monitors[1].Id);
        Assert.Equal("Écran 2 · DISPLAY2", monitors[1].DisplayName);
    }

    private static MonitorSnapshot Monitor(string id, string device, int left, bool isPrimary) => new(
        id,
        device,
        new WindowBounds(left, 0, 1920, 1080),
        new WindowBounds(left, 0, 1920, 1040),
        isPrimary);
}
