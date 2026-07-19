using System.Diagnostics;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Programs.Launching;

public sealed class WindowsProgramLauncher : IProgramLauncher
{
    private readonly IExecutableLaunchTargetResolver _targetResolver;
    private readonly ITextLocalizer? _text;
    private readonly IDiagnosticLogger _log;

    public WindowsProgramLauncher(IExecutableLaunchTargetResolver targetResolver)
        : this(targetResolver, null, NullDiagnosticLogger.Instance)
    {
    }

    public WindowsProgramLauncher(
        IExecutableLaunchTargetResolver targetResolver,
        ITextLocalizer? text,
        IDiagnosticLogger log)
    {
        _targetResolver = targetResolver;
        _text = text;
        _log = log;
    }

    public void Launch(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);

        string resolvedTarget = _targetResolver.Resolve(target);
        _log.Info($"Program launch requested. Target=\"{resolvedTarget}\".");
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(resolvedTarget)
            {
                UseShellExecute = true,
            });

            if (process is null && File.Exists(resolvedTarget))
            {
                throw new InvalidOperationException(
                    _text?.Format("ProgramLaunchFailedFormat", resolvedTarget) ??
                    $"Unable to launch '{resolvedTarget}'.");
            }

            _log.Info(
                $"Program launch accepted by Windows. Target=\"{resolvedTarget}\"; " +
                $"newProcess={(process is null ? "no (existing shell process reused)" : $"yes, pid={process.Id}")}.");
        }
        catch (Exception error)
        {
            _log.Failure($"Program launch failed. Target=\"{resolvedTarget}\".", error);
            throw;
        }
    }
}
