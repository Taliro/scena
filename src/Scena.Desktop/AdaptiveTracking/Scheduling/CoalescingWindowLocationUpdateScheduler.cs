using System.Collections.Concurrent;
using Scena.Desktop.AdaptiveTracking.Hooks;

namespace Scena.Desktop.AdaptiveTracking.Scheduling;

public sealed class CoalescingWindowLocationUpdateScheduler : IWindowLocationUpdateScheduler
{
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private readonly ConcurrentDictionary<string, WindowLocationChangedEventArgs> _pending =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Timer _timer;
    private int _armed;
    private int _draining;
    private bool _disposed;

    public CoalescingWindowLocationUpdateScheduler()
    {
        _timer = new Timer(Drain);
    }

    public event EventHandler<WindowLocationChangedEventArgs>? UpdateReady;

    public void Schedule(WindowLocationChangedEventArgs update)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(update);
        _pending[update.Handle] = update;
        Arm();
    }

    public void Clear() => _pending.Clear();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _pending.Clear();
        _timer.Dispose();
        GC.SuppressFinalize(this);
    }

    private void Arm()
    {
        if (Interlocked.CompareExchange(ref _armed, 1, 0) == 0)
        {
            _timer.Change(FrameInterval, Timeout.InfiniteTimeSpan);
        }
    }

    private void Drain(object? state)
    {
        _ = state;
        if (_disposed || Interlocked.Exchange(ref _draining, 1) != 0)
        {
            return;
        }

        try
        {
            foreach ((string handle, WindowLocationChangedEventArgs update) in _pending.ToArray())
            {
                if (_pending.TryRemove(new KeyValuePair<string, WindowLocationChangedEventArgs>(handle, update)))
                {
                    UpdateReady?.Invoke(this, update);
                }
            }
        }
        finally
        {
            Interlocked.Exchange(ref _draining, 0);
            Interlocked.Exchange(ref _armed, 0);
            if (!_disposed && !_pending.IsEmpty)
            {
                Arm();
            }
        }
    }
}
