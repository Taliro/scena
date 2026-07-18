using CommunityToolkit.Mvvm.Input;

namespace Scena.Desktop.Palette;

public sealed class PaletteItemViewModel
{
    public PaletteItemViewModel(
        string name,
        string subtitle,
        string shortcut,
        Func<Task> activateAsync,
        object? icon = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(activateAsync);
        Name = name;
        Subtitle = subtitle;
        Shortcut = shortcut;
        ActivateCommand = new AsyncRelayCommand(activateAsync);
        Icon = icon;
    }

    public string Name { get; }

    public string Subtitle { get; }

    public string Shortcut { get; }

    public IAsyncRelayCommand ActivateCommand { get; }

    public object? Icon { get; }
}
