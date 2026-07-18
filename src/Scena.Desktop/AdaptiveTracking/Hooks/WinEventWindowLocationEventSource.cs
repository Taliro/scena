using System.ComponentModel;
using System.Collections.Concurrent;
using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Interop;

namespace Scena.Desktop.AdaptiveTracking.Hooks;

public sealed class WinEventWindowLocationEventSource : IWindowLocationEventSource
{
    private readonly ConcurrentDictionary<nint, string> _trackedHandles = [];
    private readonly List<nint> _hooks = [];
    private readonly AdaptiveTrackingNativeMethods.WinEventDelegate _callback;
    private bool _isDisposed;

    public WinEventWindowLocationEventSource()
    {
        _callback = OnWinEvent;
    }

    public event EventHandler<WindowLocationChangedEventArgs>? LocationChanged;

    public void UpdateTrackedHandles(IEnumerable<string> windowHandles)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        ArgumentNullException.ThrowIfNull(windowHandles);

        ReleaseHooks();
        _trackedHandles.Clear();
        foreach (string handle in windowHandles.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (TrackedWindowHandle.TryParse(handle, out nint nativeHandle))
            {
                _trackedHandles[nativeHandle] = handle;
            }
        }

        RegisterProcessHooks();
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        ReleaseHooks();
        _trackedHandles.Clear();
    }

    private void RegisterProcessHooks()
    {
        HashSet<uint> processIds = [];
        foreach (nint window in _trackedHandles.Keys)
        {
            _ = AdaptiveTrackingNativeMethods.GetWindowThreadProcessId(window, out uint processId);
            if (processId != 0)
            {
                processIds.Add(processId);
            }
        }

        foreach (uint processId in processIds)
        {
            nint hook = AdaptiveTrackingNativeMethods.SetWinEventHook(
                AdaptiveTrackingNativeMethods.EventObjectLocationChange,
                AdaptiveTrackingNativeMethods.EventObjectLocationChange,
                nint.Zero,
                _callback,
                processId,
                0,
                AdaptiveTrackingNativeMethods.WinEventOutOfContext |
                AdaptiveTrackingNativeMethods.WinEventSkipOwnProcess);
            if (hook == nint.Zero)
            {
                ReleaseHooks();
                throw new Win32Exception();
            }

            _hooks.Add(hook);
        }
    }

    private void ReleaseHooks()
    {
        foreach (nint hook in _hooks)
        {
            AdaptiveTrackingNativeMethods.UnhookWinEvent(hook);
        }

        _hooks.Clear();
    }

    private void OnWinEvent(
        nint hook,
        uint eventType,
        nint window,
        int objectId,
        int childId,
        uint eventThread,
        uint eventTime)
    {
        try
        {
            if (eventType != AdaptiveTrackingNativeMethods.EventObjectLocationChange ||
                objectId != AdaptiveTrackingNativeMethods.ObjectIdWindow ||
                childId != AdaptiveTrackingNativeMethods.ChildIdSelf)
            {
                return;
            }

            if (!_trackedHandles.TryGetValue(window, out string? handle))
            {
                return;
            }

            if (!AdaptiveTrackingNativeMethods.GetWindowRect(window, out NativeRect rect))
            {
                return;
            }

            WindowBounds bounds = rect.ToWindowBounds();
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                LocationChanged?.Invoke(this, new WindowLocationChangedEventArgs(handle, bounds));
            }
        }
        catch
        {
            // A managed exception must never cross the native WinEvent callback boundary.
        }
    }
}
