using System.Runtime.InteropServices;
using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.AdaptiveTracking.Interop;

internal static class WindowFrameBounds
{
    private const int MaximumFrameInset = 64;

    internal static bool TryGetVisible(nint window, out WindowBounds bounds)
    {
        if (TryGetExtended(window, out NativeRect visible) ||
            AdaptiveTrackingNativeMethods.GetWindowRect(window, out visible))
        {
            bounds = visible.ToWindowBounds();
            return true;
        }

        bounds = default!;
        return false;
    }

    internal static WindowBounds Compensate(nint window, WindowBounds visibleBounds)
    {
        if (!AdaptiveTrackingNativeMethods.GetWindowRect(window, out NativeRect outer) ||
            !TryGetExtended(window, out NativeRect visible))
        {
            return visibleBounds;
        }

        int left = visible.Left - outer.Left;
        int top = visible.Top - outer.Top;
        int right = outer.Right - visible.Right;
        int bottom = outer.Bottom - visible.Bottom;
        return IsValid(left, top, right, bottom)
            ? new WindowBounds(
                visibleBounds.Left - left,
                visibleBounds.Top - top,
                visibleBounds.Width + left + right,
                visibleBounds.Height + top + bottom)
            : visibleBounds;
    }

    private static bool TryGetExtended(nint window, out NativeRect bounds) =>
        AdaptiveTrackingNativeMethods.DwmGetWindowAttribute(
            window,
            AdaptiveTrackingNativeMethods.ExtendedFrameBounds,
            out bounds,
            (uint)Marshal.SizeOf<NativeRect>()) >= 0;

    private static bool IsValid(params int[] insets) =>
        insets.All(inset => inset is >= 0 and <= MaximumFrameInset);
}
