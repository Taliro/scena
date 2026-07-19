using System.Globalization;
using System.Runtime.InteropServices;

namespace Scena.Desktop.Programs.Capture.Shell;

public sealed class ComShellWindowLocationResolver : IShellWindowLocationResolver
{
    public string? ResolveDirectory(string windowHandle)
    {
        if (!TryParseHandle(windowHandle, out long expectedHandle))
        {
            return null;
        }

        Type? shellType = Type.GetTypeFromProgID("Shell.Application");
        object? shell = shellType is null ? null : Activator.CreateInstance(shellType);
        if (shell is null)
        {
            return null;
        }

        object? windows = null;
        try
        {
            windows = shellType!.InvokeMember(
                "Windows",
                System.Reflection.BindingFlags.InvokeMethod,
                null,
                shell,
                null,
                CultureInfo.InvariantCulture);
            return FindDirectory(windows, expectedHandle);
        }
        catch (Exception exception) when (
            exception is COMException or InvalidCastException or System.Reflection.TargetInvocationException)
        {
            return null;
        }
        finally
        {
            Release(windows);
            Release(shell);
        }
    }

    private static string? FindDirectory(object? windows, long expectedHandle)
    {
        if (windows is null)
        {
            return null;
        }

        Type windowsType = windows.GetType();
        int count = Convert.ToInt32(windowsType.InvokeMember(
            "Count",
            System.Reflection.BindingFlags.GetProperty,
            null,
            windows,
            null,
            CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        for (int index = 0; index < count; index++)
        {
            object? shellWindow = null;
            try
            {
                shellWindow = windowsType.InvokeMember(
                    "Item",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null,
                    windows,
                    [index],
                    CultureInfo.InvariantCulture);
                if (shellWindow is null || GetHandle(shellWindow) != expectedHandle)
                {
                    continue;
                }

                string? locationUrl = shellWindow.GetType().InvokeMember(
                    "LocationURL",
                    System.Reflection.BindingFlags.GetProperty,
                    null,
                    shellWindow,
                    null,
                    CultureInfo.InvariantCulture) as string;
                return ToDirectory(locationUrl);
            }
            finally
            {
                Release(shellWindow);
            }
        }

        return null;
    }

    private static long GetHandle(object shellWindow) => Convert.ToInt64(
        shellWindow.GetType().InvokeMember(
            "HWND",
            System.Reflection.BindingFlags.GetProperty,
            null,
            shellWindow,
            null,
            CultureInfo.InvariantCulture),
        CultureInfo.InvariantCulture);

    private static string? ToDirectory(string? locationUrl)
    {
        if (string.IsNullOrWhiteSpace(locationUrl) ||
            !Uri.TryCreate(locationUrl, UriKind.Absolute, out Uri? uri) ||
            !uri.IsFile)
        {
            return null;
        }

        return Path.GetFullPath(uri.LocalPath);
    }

    private static bool TryParseHandle(string value, out long handle)
    {
        ReadOnlySpan<char> text = value.AsSpan();
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            text = text[2..];
        }

        return long.TryParse(
            text,
            NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture,
            out handle);
    }

    private static void Release(object? instance)
    {
        if (instance is not null && Marshal.IsComObject(instance))
        {
            Marshal.FinalReleaseComObject(instance);
        }
    }
}
