using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking;
using Scena.Desktop.AdaptiveTracking.Grouping;
using Scena.Desktop.AdaptiveTracking.Hooks;
using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Desktop.AdaptiveTracking.Positioning;
using Scena.Desktop.AdaptiveTracking.Resizing;
using Scena.Desktop.AdaptiveTracking.Scheduling;
using Scena.Desktop.WorkspaceExecution.Planning;

namespace Scena.Desktop.Tests.AdaptiveTracking;

public sealed class AdaptiveLayoutTrackerTests
{
    [Fact]
    public void TracksAppliedHandlesAndSuppressesTheResultingSelfEvents()
    {
        RecordingLocationEventSource source = new();
        RecordingBatchPositioner positioner = new();
        using AdaptiveLayoutTracker tracker = new(
            new GeometricAdaptiveWindowGroupStrategy(),
            new SharedDividerResizeStrategy(100),
            source,
            positioner,
            new ImmediateLocationUpdateScheduler());
        tracker.Update(
            [
                Target("0x1", new WindowBounds(0, 0, 500, 600)),
                Target("0x2", new WindowBounds(500, 0, 500, 600)),
            ]);

        source.Raise("0x1", new WindowBounds(0, 0, 600, 600));

        IReadOnlyList<AdaptiveTrackedWindow> firstBatch = Assert.Single(positioner.Batches);
        Assert.Equal(
            [new WindowBounds(0, 0, 600, 600), new WindowBounds(600, 0, 400, 600)],
            firstBatch.Select(window => window.Bounds));

        source.Raise("0x1", new WindowBounds(0, 0, 600, 600));
        source.Raise("0x2", new WindowBounds(600, 0, 400, 600));

        Assert.Single(positioner.Batches);
        Assert.Equal(["0x1", "0x2"], source.TrackedHandles.Order());
    }

    [Fact]
    public void ReplacingTheAppliedLayoutStopsTrackingPreviousHandles()
    {
        RecordingLocationEventSource source = new();
        using AdaptiveLayoutTracker tracker = new(
            new GeometricAdaptiveWindowGroupStrategy(),
            new SharedDividerResizeStrategy(100),
            source,
            new RecordingBatchPositioner(),
            new ImmediateLocationUpdateScheduler());
        tracker.Update(
            [
                Target("0x1", new WindowBounds(0, 0, 500, 600)),
                Target("0x2", new WindowBounds(500, 0, 500, 600)),
            ]);

        tracker.Update([]);

        Assert.Empty(source.TrackedHandles);
    }

    private static WorkspaceMoveTarget Target(string handle, WindowBounds bounds) =>
        new(handle, bounds, handle);

    private sealed class RecordingLocationEventSource : IWindowLocationEventSource
    {
        public event EventHandler<WindowLocationChangedEventArgs>? LocationChanged;

        public IReadOnlyList<string> TrackedHandles { get; private set; } = [];

        public void UpdateTrackedHandles(IEnumerable<string> windowHandles)
        {
            TrackedHandles = windowHandles.ToArray();
        }

        public void Raise(string handle, WindowBounds bounds)
        {
            if (TrackedHandles.Contains(handle, StringComparer.OrdinalIgnoreCase))
            {
                LocationChanged?.Invoke(this, new WindowLocationChangedEventArgs(handle, bounds));
            }
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingBatchPositioner : IWindowBatchPositioner
    {
        public List<IReadOnlyList<AdaptiveTrackedWindow>> Batches { get; } = [];

        public void Apply(IReadOnlyList<AdaptiveTrackedWindow> windows)
        {
            Batches.Add(windows.ToArray());
        }
    }

    private sealed class ImmediateLocationUpdateScheduler : IWindowLocationUpdateScheduler
    {
        public event EventHandler<WindowLocationChangedEventArgs>? UpdateReady;

        public void Schedule(WindowLocationChangedEventArgs update) =>
            UpdateReady?.Invoke(this, update);

        public void Clear()
        {
        }

        public void Dispose()
        {
        }
    }
}
