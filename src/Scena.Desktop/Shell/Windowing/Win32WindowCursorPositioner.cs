using System.Globalization;

namespace Scena.Desktop.Shell.Windowing;

public sealed class Win32WindowCursorPositioner : IWindowCursorPositioner
{
    public bool MoveToCenter(string windowHandle)
    {
        if (!TryParseHandle(windowHandle, out nint handle) ||
            !WindowCursorNativeMethods.IsWindow(handle) ||
            !WindowCursorNativeMethods.GetWindowRect(handle, out WindowCursorNativeMethods.NativeRect rectangle))
        {
            return false;
        }

        long width = (long)rectangle.Right - rectangle.Left;
        long height = (long)rectangle.Bottom - rectangle.Top;
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        int centerX = checked((int)(rectangle.Left + (width / 2)));
        int centerY = checked((int)(rectangle.Top + (height / 2)));
        return WindowCursorNativeMethods.SetCursorPos(centerX, centerY);
    }

    private static bool TryParseHandle(string value, out nint handle)
    {
        handle = 0;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        ReadOnlySpan<char> hexadecimal = value.AsSpan();
        if (hexadecimal.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            hexadecimal = hexadecimal[2..];
        }

        if (!nuint.TryParse(
                hexadecimal,
                NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture,
                out nuint parsed))
        {
            return false;
        }

        handle = (nint)parsed;
        return handle != 0;
    }
}
