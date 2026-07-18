using Microsoft.UI.Xaml.Input;

namespace Scena.Desktop.Shell.Shortcuts;

public interface IShellShortcutMatcher
{
    bool IsDismiss(KeyRoutedEventArgs args);
}
