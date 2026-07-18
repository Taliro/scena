using Microsoft.UI.Xaml;

namespace Scena.Desktop.Programs.Selection;

public interface IExecutablePicker
{
    Task<string?> PickAsync(Window owner);
}
