using Scena.AgentControl.Actions;
using Scena.AgentControl.Snapshots;

namespace Scena.AgentControl.Client;

public interface IWindowMover
{
    Task<WindowMovement> MoveWindowAsync(
        string handle,
        WindowBounds bounds,
        CancellationToken cancellationToken = default);

    Task<WindowMovementBatch> MoveWindowsAsync(
        IReadOnlyList<WindowMoveRequest> windows,
        CancellationToken cancellationToken = default);
}
