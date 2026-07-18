using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Desktop.Settings.Startup;

namespace Scena.Desktop.Settings;

public sealed class SettingsViewModel(IStartupRegistration startupRegistration) : ObservableObject
{
    private bool _isOpen;
    private bool _startWithWindows;

    public bool IsOpen
    {
        get => _isOpen;
        private set => SetProperty(ref _isOpen, value);
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        private set => SetProperty(ref _startWithWindows, value);
    }

    public void Initialize()
    {
        StartWithWindows = startupRegistration.IsEnabled();
    }

    public void Open()
    {
        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
    }

    public void SetStartWithWindows(bool enabled)
    {
        if (StartWithWindows == enabled)
        {
            return;
        }

        startupRegistration.SetEnabled(enabled);
        StartWithWindows = enabled;
    }
}
