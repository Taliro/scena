using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Scena.Desktop.Shell.Shortcuts;

public sealed class ShellShortcutMatcher : IShellShortcutMatcher
{
    public bool IsDismiss(KeyRoutedEventArgs args) => args.Key == VirtualKey.Escape;
}
