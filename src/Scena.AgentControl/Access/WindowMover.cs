using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Access;

public sealed class WindowMover(NamedPipeAgentClient client) : IWindowMover
{
    public Task<WindowMovement> MoveWindowAsync(
        string handle,
        WindowBounds bounds,
        CancellationToken cancellationToken = default) =>
        client.MoveWindowAsync(handle, bounds, cancellationToken);

    public Task<WindowMovementBatch> MoveWindowsAsync(
        IReadOnlyList<WindowMoveRequest> windows,
        CancellationToken cancellationToken = default) =>
        client.MoveWindowsAsync(windows, cancellationToken);
}
