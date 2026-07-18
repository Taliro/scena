using Microsoft.UI.Xaml;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace Scena.Desktop.Programs.Selection;

public sealed class ExecutablePicker : IExecutablePicker
{
    public async Task<string?> PickAsync(Window owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        FileOpenPicker picker = new();
        picker.FileTypeFilter.Add(".exe");
        WinRT.Interop.InitializeWithWindow.Initialize(
            picker,
            WinRT.Interop.WindowNative.GetWindowHandle(owner));

        StorageFile? selection = await picker.PickSingleFileAsync();
        return selection?.Path;
    }
}
