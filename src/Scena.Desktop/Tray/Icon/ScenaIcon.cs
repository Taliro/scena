using Microsoft.Win32.SafeHandles;
using Scena.Desktop.Tray.Interop;

namespace Scena.Desktop.Tray.Icon;

public sealed class ScenaIcon : SafeHandleZeroOrMinusOneIsInvalid
{
    internal ScenaIcon(nint iconHandle)
        : base(ownsHandle: true)
    {
        SetHandle(iconHandle);
    }

    protected override bool ReleaseHandle() => TrayNativeMethods.DestroyIcon(handle);
}
