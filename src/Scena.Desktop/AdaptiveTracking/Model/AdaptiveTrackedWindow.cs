using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.AdaptiveTracking.Model;

public sealed record AdaptiveTrackedWindow
{
    public AdaptiveTrackedWindow(string handle, WindowBounds bounds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(handle);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bounds), "A tracked window must have positive bounds.");
        }

        Handle = handle;
        Bounds = bounds;
    }

    public string Handle { get; }

    public WindowBounds Bounds { get; }

    public AdaptiveTrackedWindow WithBounds(WindowBounds bounds) => new(Handle, bounds);
}
