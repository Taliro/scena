using Scena.AgentControl.Actions;
using Scena.AgentControl.Client;
using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.Tests.WorkspaceExecution.Fakes;

internal sealed class RecordingWindowMover : IWindowMover
{
    public List<WindowMovement> Movements { get; } = [];

    public Func<WindowMoveRequest, bool> ShouldReportMovement { get; set; } = _ => true;

    public Task<WindowMovement> MoveWindowAsync(
        string handle,
        WindowBounds bounds,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        WindowMovement movement = new(handle, bounds);
        Movements.Add(movement);
        return Task.FromResult(movement);
    }

    public Task<WindowMovementBatch> MoveWindowsAsync(
        IReadOnlyList<WindowMoveRequest> windows,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        WindowMovement[] requestedMovements = windows
            .Select(window => new WindowMovement(window.Handle, window.Bounds))
            .ToArray();
        Movements.AddRange(requestedMovements);
        WindowMovement[] reportedMovements = windows
            .Where(ShouldReportMovement)
            .Select(window => new WindowMovement(window.Handle, window.Bounds))
            .ToArray();
        return Task.FromResult(new WindowMovementBatch(reportedMovements));
    }
}
