namespace Scena.AgentControl.Snapshots;

public sealed record MonitorSnapshot(
    string Id,
    string DeviceName,
    WindowBounds Bounds,
    WindowBounds WorkArea,
    bool IsPrimary);
