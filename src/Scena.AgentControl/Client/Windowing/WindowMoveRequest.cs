using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Client;

public sealed record WindowMoveRequest
{
    public WindowMoveRequest(string handle, WindowBounds bounds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(handle);
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bounds), "Window bounds must have a positive size.");
        }

        Handle = handle;
        Bounds = bounds;
    }

    public string Handle { get; }

    public WindowBounds Bounds { get; }
}
