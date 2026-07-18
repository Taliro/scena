using System.Globalization;

namespace Scena.Desktop.AdaptiveTracking.Interop;

internal static class TrackedWindowHandle
{
    internal static bool TryParse(string handle, out nint nativeHandle)
    {
        nativeHandle = nint.Zero;
        if (string.IsNullOrWhiteSpace(handle) ||
            !(handle.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) ||
            !ulong.TryParse(handle.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong value) ||
            value == 0 ||
            (IntPtr.Size == 4 && value > uint.MaxValue))
        {
            return false;
        }

        nativeHandle = unchecked((nint)(long)value);
        return true;
    }
}
