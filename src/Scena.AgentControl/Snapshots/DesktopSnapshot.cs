using System.Text.Json.Serialization;

namespace Scena.AgentControl.Snapshots;

public sealed record DesktopSnapshot
{
    [JsonConstructor]
    public DesktopSnapshot(
        ulong capturedAtUnixMs,
        IReadOnlyList<MonitorSnapshot>? monitors,
        IReadOnlyList<WindowSnapshot>? windows)
    {
        CapturedAtUnixMs = capturedAtUnixMs;
        Monitors = monitors ?? Array.Empty<MonitorSnapshot>();
        Windows = windows ?? Array.Empty<WindowSnapshot>();
    }

    public ulong CapturedAtUnixMs { get; }

    public IReadOnlyList<MonitorSnapshot> Monitors { get; }

    public IReadOnlyList<WindowSnapshot> Windows { get; }
}
