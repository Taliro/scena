using System.Diagnostics;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Programs.Launching;

public sealed class WindowsProgramLauncher : IProgramLauncher
{
    private readonly IExecutableLaunchTargetResolver _targetResolver;
    private readonly ITextLocalizer? _text;

    public WindowsProgramLauncher(IExecutableLaunchTargetResolver targetResolver)
        : this(targetResolver, null)
    {
    }

    public WindowsProgramLauncher(
        IExecutableLaunchTargetResolver targetResolver,
        ITextLocalizer? text)
    {
        _targetResolver = targetResolver;
        _text = text;
    }

    public void Launch(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);

        string resolvedTarget = _targetResolver.Resolve(target);
        using Process? process = Process.Start(new ProcessStartInfo(resolvedTarget)
        {
            UseShellExecute = true,
        });

        if (process is null)
        {
            throw new InvalidOperationException(
                _text?.Format("ProgramLaunchFailedFormat", resolvedTarget) ??
                $"Unable to launch '{resolvedTarget}'.");
        }
    }
}
