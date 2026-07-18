using CommunityToolkit.Mvvm.ComponentModel;

namespace Scena.Desktop.Shell.Status;

public sealed class ShellStatusViewModel : ObservableObject
{
    private bool _hasError;
    private string? _message;

    public bool HasError
    {
        get => _hasError;
        private set => SetProperty(ref _hasError, value);
    }

    public string? Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    public void Report(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        Message = error.Message;
        HasError = true;
    }

    public void Clear()
    {
        HasError = false;
        Message = null;
    }
}
