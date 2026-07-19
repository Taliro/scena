using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Grouping;
using Scena.Desktop.AdaptiveTracking.Hooks;
using Scena.Desktop.AdaptiveTracking.Model;
using Scena.Desktop.AdaptiveTracking.Positioning;
using Scena.Desktop.AdaptiveTracking.Resizing;
using Scena.Desktop.AdaptiveTracking.Scheduling;
using Scena.Desktop.WorkspaceExecution.Planning;

namespace Scena.Desktop.AdaptiveTracking;

public sealed class AdaptiveLayoutTracker : IAdaptiveLayoutTracker
{
    private readonly IAdaptiveWindowGroupStrategy _groupStrategy;
    private readonly ISharedDividerResizeStrategy _resizeStrategy;
    private readonly IWindowLocationEventSource _locationEventSource;
    private readonly IWindowBatchPositioner _windowPositioner;
    private readonly IWindowLocationUpdateScheduler _updateScheduler;
    private readonly object _syncRoot = new();
    private readonly Dictionary<string, AdaptiveWindowGroup> _groupsByHandle =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, WindowBounds> _expectedBounds =
        new(StringComparer.OrdinalIgnoreCase);
    private bool _isApplying;
    private bool _isDisposed;

    public AdaptiveLayoutTracker(
        IAdaptiveWindowGroupStrategy groupStrategy,
        ISharedDividerResizeStrategy resizeStrategy,
        IWindowLocationEventSource locationEventSource,
        IWindowBatchPositioner windowPositioner,
        IWindowLocationUpdateScheduler updateScheduler)
    {
        _groupStrategy = groupStrategy;
        _resizeStrategy = resizeStrategy;
        _locationEventSource = locationEventSource;
        _windowPositioner = windowPositioner;
        _updateScheduler = updateScheduler;
        _locationEventSource.LocationChanged += OnWindowLocationChanged;
        _updateScheduler.UpdateReady += OnScheduledWindowLocationChanged;
    }

    public void Update(IReadOnlyList<WorkspaceMoveTarget> appliedTargets)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentNullException.ThrowIfNull(appliedTargets);

        lock (_syncRoot)
        {
            _updateScheduler.Clear();
            IReadOnlyList<AdaptiveWindowGroup> groups = _groupStrategy.Infer(appliedTargets);
            _groupsByHandle.Clear();
            _expectedBounds.Clear();

            foreach (AdaptiveWindowGroup group in groups)
            {
                foreach (AdaptiveTrackedWindow window in group.Windows)
                {
                    _groupsByHandle.Add(window.Handle, group);
                }
            }

            _locationEventSource.UpdateTrackedHandles(_groupsByHandle.Keys);
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _locationEventSource.LocationChanged -= OnWindowLocationChanged;
        _updateScheduler.UpdateReady -= OnScheduledWindowLocationChanged;
        _locationEventSource.Dispose();
        _updateScheduler.Dispose();
        _groupsByHandle.Clear();
        _expectedBounds.Clear();
    }

    private void OnWindowLocationChanged(object? sender, WindowLocationChangedEventArgs eventArgs)
    {
        _ = sender;
        if (!_isDisposed)
        {
            _updateScheduler.Schedule(eventArgs);
        }
    }

    private void OnScheduledWindowLocationChanged(object? sender, WindowLocationChangedEventArgs eventArgs)
    {
        _ = sender;
        lock (_syncRoot)
        {
            if (_isDisposed || _isApplying)
            {
                return;
            }

            if (_expectedBounds.Remove(eventArgs.Handle, out _))
            {
                return;
            }

            if (!_groupsByHandle.TryGetValue(eventArgs.Handle, out AdaptiveWindowGroup? group))
            {
                return;
            }

            AdaptiveResizePlan? plan = _resizeStrategy.Resize(group, eventArgs.Handle, eventArgs.Bounds);
            if (plan is null)
            {
                return;
            }

            Apply(plan);
        }
    }

    private void Apply(AdaptiveResizePlan plan)
    {
        foreach (AdaptiveTrackedWindow window in plan.WindowsToMove)
        {
            _expectedBounds[window.Handle] = window.Bounds;
        }

        _isApplying = true;
        try
        {
            _windowPositioner.Apply(plan.WindowsToMove);
            foreach (AdaptiveTrackedWindow window in plan.Group.Windows)
            {
                _groupsByHandle[window.Handle] = plan.Group;
            }
        }
        catch
        {
            foreach (AdaptiveTrackedWindow window in plan.WindowsToMove)
            {
                _expectedBounds.Remove(window.Handle);
            }
        }
        finally
        {
            _isApplying = false;
        }
    }
}
