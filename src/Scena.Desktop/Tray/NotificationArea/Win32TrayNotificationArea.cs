using System.ComponentModel;
using System.Runtime.InteropServices;
using Scena.Desktop.Tray.Icon;
using Scena.Desktop.Tray.Interop;
using Scena.Desktop.Tray.Menu;

namespace Scena.Desktop.Tray.NotificationArea;

public sealed class Win32TrayNotificationArea : ITrayNotificationArea
{
    private const uint IconIdentifier = 1;
    private const uint CallbackMessage = 0x8053;
    private const uint LeftButtonUp = 0x0202;
    private const uint LeftButtonDoubleClick = 0x0203;
    private const uint RightButtonUp = 0x0205;
    private const uint ContextMenu = 0x007B;
    private const uint WindowSetIcon = 0x0080;
    private const nuint SubclassIdentifier = 0x5343454E;
    private readonly IScenaIconFactory _iconFactory;
    private readonly ITrayCommandMenu _commandMenu;
    private readonly TrayNativeMethods.SubclassProcedure _subclassProcedure;
    private nint _windowHandle;
    private ScenaIcon? _trayIcon;
    private ScenaIcon? _smallWindowIcon;
    private ScenaIcon? _largeWindowIcon;
    private bool _attached;

    public Win32TrayNotificationArea(IScenaIconFactory iconFactory, ITrayCommandMenu commandMenu)
    {
        _iconFactory = iconFactory;
        _commandMenu = commandMenu;
        _subclassProcedure = HandleWindowMessage;
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? QuitRequested;

    public void Attach(nint windowHandle)
    {
        if (_attached)
        {
            throw new InvalidOperationException("The notification-area icon is already attached.");
        }

        _windowHandle = windowHandle;
        _trayIcon = _iconFactory.Create(32);
        _smallWindowIcon = _iconFactory.Create(16);
        _largeWindowIcon = _iconFactory.Create(32);

        if (!TrayNativeMethods.SetWindowSubclass(windowHandle, _subclassProcedure, SubclassIdentifier, 0))
        {
            DisposeIcons();
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Scena could not observe tray messages.");
        }

        TrayNativeMethods.SendMessage(windowHandle, WindowSetIcon, 0, _smallWindowIcon.DangerousGetHandle());
        TrayNativeMethods.SendMessage(windowHandle, WindowSetIcon, 1, _largeWindowIcon.DangerousGetHandle());

        TrayNativeMethods.NotifyIconData iconData = CreateIconData();
        if (!TrayNativeMethods.ShellNotifyIcon(TrayNativeMethods.NotifyIconMessage.Add, ref iconData))
        {
            TrayNativeMethods.RemoveWindowSubclass(windowHandle, _subclassProcedure, SubclassIdentifier);
            DisposeIcons();
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Scena could not enter the notification area.");
        }

        iconData.VersionOrTimeout = TrayNativeMethods.NotifyIconVersion.Four;
        TrayNativeMethods.ShellNotifyIcon(TrayNativeMethods.NotifyIconMessage.SetVersion, ref iconData);
        _attached = true;
    }

    public void Dispose()
    {
        if (!_attached)
        {
            DisposeIcons();
            return;
        }

        TrayNativeMethods.NotifyIconData iconData = CreateIconData();
        TrayNativeMethods.ShellNotifyIcon(TrayNativeMethods.NotifyIconMessage.Delete, ref iconData);
        TrayNativeMethods.RemoveWindowSubclass(_windowHandle, _subclassProcedure, SubclassIdentifier);
        TrayNativeMethods.SendMessage(_windowHandle, WindowSetIcon, 0, 0);
        TrayNativeMethods.SendMessage(_windowHandle, WindowSetIcon, 1, 0);
        DisposeIcons();
        _attached = false;
        _windowHandle = 0;
        GC.SuppressFinalize(this);
    }

    private nint HandleWindowMessage(
        nint windowHandle,
        uint message,
        nint wordParameter,
        nint longParameter,
        nuint subclassId,
        nuint referenceData)
    {
        try
        {
            if (message == CallbackMessage)
            {
                uint mouseMessage = unchecked((uint)longParameter.ToInt64()) & 0xFFFF;
                if (mouseMessage is LeftButtonUp or LeftButtonDoubleClick)
                {
                    OpenRequested?.Invoke(this, EventArgs.Empty);
                    return 0;
                }

                if (mouseMessage is RightButtonUp or ContextMenu)
                {
                    Dispatch(_commandMenu.Show(windowHandle));
                    return 0;
                }
            }
        }
        catch (Exception)
        {
            // Exceptions must never cross the unmanaged window-procedure boundary.
        }

        return TrayNativeMethods.DefSubclassProc(windowHandle, message, wordParameter, longParameter);
    }

    private void Dispatch(TrayMenuCommand command)
    {
        if (command == TrayMenuCommand.Open)
        {
            OpenRequested?.Invoke(this, EventArgs.Empty);
        }
        else if (command == TrayMenuCommand.Quit)
        {
            QuitRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private TrayNativeMethods.NotifyIconData CreateIconData() => new()
    {
        Size = (uint)Marshal.SizeOf<TrayNativeMethods.NotifyIconData>(),
        WindowHandle = _windowHandle,
        Identifier = IconIdentifier,
        Flags = TrayNativeMethods.NotifyIconFlags.Message |
                TrayNativeMethods.NotifyIconFlags.Icon |
                TrayNativeMethods.NotifyIconFlags.Tip,
        CallbackMessage = CallbackMessage,
        IconHandle = _trayIcon?.DangerousGetHandle() ?? 0,
        ToolTip = "Scena — gestionnaire d’espaces de travail",
        Info = string.Empty,
        InfoTitle = string.Empty,
    };

    private void DisposeIcons()
    {
        _trayIcon?.Dispose();
        _smallWindowIcon?.Dispose();
        _largeWindowIcon?.Dispose();
        _trayIcon = null;
        _smallWindowIcon = null;
        _largeWindowIcon = null;
    }
}
