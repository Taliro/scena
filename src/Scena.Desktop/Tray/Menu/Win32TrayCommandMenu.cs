using Scena.Desktop.Tray.Interop;

namespace Scena.Desktop.Tray.Menu;

public sealed class Win32TrayCommandMenu : ITrayCommandMenu
{
    private const uint OpenCommand = 1;
    private const uint QuitCommand = 2;

    public TrayMenuCommand Show(nint ownerWindow)
    {
        nint menu = TrayNativeMethods.CreatePopupMenu();
        if (menu == 0)
        {
            return TrayMenuCommand.None;
        }

        try
        {
            TrayNativeMethods.AppendMenu(menu, TrayNativeMethods.MenuFlags.String, OpenCommand, "Ouvrir Scena");
            TrayNativeMethods.AppendMenu(menu, TrayNativeMethods.MenuFlags.Separator, 0, string.Empty);
            TrayNativeMethods.AppendMenu(menu, TrayNativeMethods.MenuFlags.String, QuitCommand, "Quitter Scena");
            TrayNativeMethods.GetCursorPosition(out TrayNativeMethods.Point cursor);
            TrayNativeMethods.SetForegroundWindow(ownerWindow);
            uint selected = TrayNativeMethods.TrackPopupMenu(
                menu,
                TrayNativeMethods.TrackPopupMenuFlags.RightButton |
                TrayNativeMethods.TrackPopupMenuFlags.ReturnCommand |
                TrayNativeMethods.TrackPopupMenuFlags.NoNotify,
                cursor.X,
                cursor.Y,
                ownerWindow);
            TrayNativeMethods.PostMessage(ownerWindow, 0, 0, 0);

            return selected switch
            {
                OpenCommand => TrayMenuCommand.Open,
                QuitCommand => TrayMenuCommand.Quit,
                _ => TrayMenuCommand.None,
            };
        }
        finally
        {
            TrayNativeMethods.DestroyMenu(menu);
        }
    }
}
