using System.Globalization;

namespace Scena.Desktop.WorkspaceExecution.Transitions;

public sealed class Win32WorkspaceWindowFocus : IWorkspaceWindowFocus
{
    public bool BringToForeground(string handle)
    {
        if (!TryParseHandle(handle, out nint window) || !WorkspaceFocusNativeMethods.IsWindow(window))
        {
            return false;
        }

        nint foreground = WorkspaceFocusNativeMethods.GetForegroundWindow();
        uint currentThread = WorkspaceFocusNativeMethods.GetCurrentThreadId();
        uint foregroundThread = foreground == 0
            ? 0
            : WorkspaceFocusNativeMethods.GetWindowThreadProcessId(foreground, 0);
        bool inputAttached = foregroundThread != 0 &&
                             foregroundThread != currentThread &&
                             WorkspaceFocusNativeMethods.AttachThreadInput(
                                 currentThread,
                                 foregroundThread,
                                 true);
        try
        {
            bool broughtToTop = WorkspaceFocusNativeMethods.SetWindowPos(
                window,
                WorkspaceFocusNativeMethods.Top,
                0,
                0,
                0,
                0,
                WorkspaceFocusNativeMethods.NoMove |
                WorkspaceFocusNativeMethods.NoSize |
                WorkspaceFocusNativeMethods.ShowWindow);
            bool focused = WorkspaceFocusNativeMethods.SetForegroundWindow(window);
            return broughtToTop && focused;
        }
        finally
        {
            if (inputAttached)
            {
                WorkspaceFocusNativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
            }
        }
    }

    private static bool TryParseHandle(string value, out nint handle)
    {
        handle = 0;
        ReadOnlySpan<char> text = value.AsSpan();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }

        if (!nuint.TryParse(
                text,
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
