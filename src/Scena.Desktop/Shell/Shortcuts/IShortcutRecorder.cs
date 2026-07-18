using Microsoft.UI.Xaml.Input;

namespace Scena.Desktop.Shell.Shortcuts;

public interface IShortcutRecorder
{
    bool TryCapture(KeyRoutedEventArgs args, out string shortcut);
}
