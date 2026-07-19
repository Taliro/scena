using System.ComponentModel;
using Scena.AgentControl.Snapshots;
using Scena.Desktop.AdaptiveTracking.Interop;
using Scena.Desktop.AdaptiveTracking.Model;

namespace Scena.Desktop.AdaptiveTracking.Positioning;

public sealed class DeferWindowBatchPositioner : IWindowBatchPositioner
{
    public void Apply(IReadOnlyList<AdaptiveTrackedWindow> windows)
    {
        ArgumentNullException.ThrowIfNull(windows);
        if (windows.Count == 0)
        {
            return;
        }

        (nint Handle, AdaptiveTrackedWindow Window)[] nativeWindows = windows
            .Select(window => TrackedWindowHandle.TryParse(window.Handle, out nint handle)
                ? (handle, window)
                : throw new ArgumentException($"Invalid HWND '{window.Handle}'.", nameof(windows)))
            .ToArray();

        nint positionInfo = AdaptiveTrackingNativeMethods.BeginDeferWindowPos(nativeWindows.Length);
        if (positionInfo != nint.Zero)
        {
            foreach ((nint handle, AdaptiveTrackedWindow window) in nativeWindows)
            {
                WindowBounds bounds = WindowFrameBounds.Compensate(handle, window.Bounds);
                positionInfo = AdaptiveTrackingNativeMethods.DeferWindowPos(
                    positionInfo,
                    handle,
                    nint.Zero,
                    bounds.Left,
                    bounds.Top,
                    bounds.Width,
                    bounds.Height,
                    AdaptiveTrackingNativeMethods.SwpNoActivate |
                    AdaptiveTrackingNativeMethods.SwpNoZOrder);
                if (positionInfo == nint.Zero)
                {
                    break;
                }
            }

            if (positionInfo != nint.Zero)
            {
                if (!AdaptiveTrackingNativeMethods.EndDeferWindowPos(positionInfo))
                {
                    throw new Win32Exception();
                }

                return;
            }
        }

        ApplyIndividually(nativeWindows);
    }

    private static void ApplyIndividually(
        IEnumerable<(nint Handle, AdaptiveTrackedWindow Window)> nativeWindows)
    {
        foreach ((nint handle, AdaptiveTrackedWindow window) in nativeWindows)
        {
            WindowBounds bounds = WindowFrameBounds.Compensate(handle, window.Bounds);
            bool succeeded = AdaptiveTrackingNativeMethods.SetWindowPos(
                handle,
                nint.Zero,
                bounds.Left,
                bounds.Top,
                bounds.Width,
                bounds.Height,
                AdaptiveTrackingNativeMethods.SwpNoActivate |
                AdaptiveTrackingNativeMethods.SwpNoZOrder);
            if (!succeeded)
            {
                throw new Win32Exception();
            }
        }
    }
}
