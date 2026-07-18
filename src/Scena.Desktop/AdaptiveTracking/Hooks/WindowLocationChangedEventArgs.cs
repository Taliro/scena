using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.AdaptiveTracking.Hooks;

public sealed class WindowLocationChangedEventArgs(string handle, WindowBounds bounds) : EventArgs
{
    public string Handle { get; } = handle;

    public WindowBounds Bounds { get; } = bounds;
}
