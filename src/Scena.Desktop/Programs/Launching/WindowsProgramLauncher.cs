using System.Diagnostics;

namespace Scena.Desktop.Programs.Launching;

public sealed class WindowsProgramLauncher(
    IExecutableLaunchTargetResolver targetResolver) : IProgramLauncher
{
    public void Launch(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);

        string resolvedTarget = targetResolver.Resolve(target);
        using Process? process = Process.Start(new ProcessStartInfo(resolvedTarget)
        {
            UseShellExecute = true,
        });

        if (process is null)
        {
            throw new InvalidOperationException($"Impossible de lancer '{resolvedTarget}'.");
        }
    }
}
