using CommunityToolkit.Mvvm.Input;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Discovery;

public sealed class ObservedWindowViewModel
{
    public ObservedWindowViewModel(
        string handle,
        string title,
        string className,
        string executablePath,
        uint processId,
        Func<string, Task> activateAsync,
        object? icon = null,
        string? launchTarget = null,
        ProgramLaunchKind launchKind = ProgramLaunchKind.Executable,
        WindowMatchCriteria? windowMatch = null)
    {
        Handle = handle;
        Title = title;
        ClassName = className;
        ExecutablePath = executablePath;
        ProcessId = processId;
        ProcessName = Path.GetFileNameWithoutExtension(executablePath);
        LaunchTarget = string.IsNullOrWhiteSpace(launchTarget) ? executablePath : launchTarget;
        LaunchKind = launchKind;
        WindowMatch = windowMatch ?? CreateWindowMatch(className, title);
        string identity = string.IsNullOrWhiteSpace(ProcessName) ? className : ProcessName;
        Subtitle = string.IsNullOrWhiteSpace(identity) ? $"PID {processId}" : $"{identity} · PID {processId}";
        ActivateCommand = new AsyncRelayCommand(() => activateAsync(Handle));
        Icon = icon;
    }

    public string Handle { get; }

    public string Title { get; }

    public string ClassName { get; }

    public string ExecutablePath { get; }

    public uint ProcessId { get; }

    public string ProcessName { get; }

    public string LaunchTarget { get; }

    public ProgramLaunchKind LaunchKind { get; }

    public WindowMatchCriteria? WindowMatch { get; }

    public string Subtitle { get; }

    public IAsyncRelayCommand ActivateCommand { get; }

    public object? Icon { get; }

    private static WindowMatchCriteria? CreateWindowMatch(string className, string title) =>
        string.IsNullOrWhiteSpace(className) && string.IsNullOrWhiteSpace(title)
            ? null
            : new WindowMatchCriteria(className, title);
}
