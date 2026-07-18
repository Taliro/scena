namespace Scena.AgentControl.Snapshots;

public sealed record WindowSnapshot(
    string Handle,
    uint ProcessId,
    string ExecutablePath,
    string Title,
    string ClassName,
    WindowBounds Bounds,
    bool IsVisible);
