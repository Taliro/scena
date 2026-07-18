using System.Diagnostics;
using System.ComponentModel;
using Scena.AgentControl.Launching.Processes.Lifetime;

namespace Scena.AgentControl.Launching.Processes;

public sealed class AgentProcessSupervisor(IAgentProcessLifetimeGuard lifetimeGuard) : IAgentProcessSupervisor
{
    private readonly object _syncRoot = new();
    private Process? _ownedProcess;
    private bool _disposed;

    public void Start()
    {
        lock (_syncRoot)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_ownedProcess is { HasExited: false })
            {
                return;
            }

            _ownedProcess?.Dispose();
            string executable = Path.Combine(AppContext.BaseDirectory, "scena-agent.exe");
            if (!File.Exists(executable))
            {
                throw new FileNotFoundException("The Scena agent executable is missing.", executable);
            }

            Process process = Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            }) ?? throw new InvalidOperationException("The Scena agent could not be started.");

            try
            {
                lifetimeGuard.Attach(process);
                _ownedProcess = process;
            }
            catch
            {
                StopFailedStart(process);
                throw;
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        Process? process;
        lock (_syncRoot)
        {
            process = _ownedProcess;
            _ownedProcess = null;
        }

        if (process is null)
        {
            return;
        }

        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception)
        {
            // The process ended between the state check and termination.
        }
        finally
        {
            process.Dispose();
        }
    }

    public void Dispose()
    {
        Process? process;
        lock (_syncRoot)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            process = _ownedProcess;
            _ownedProcess = null;
        }

        if (process is not null)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit();
                }
            }
            catch (Exception error) when (error is InvalidOperationException or Win32Exception)
            {
                // Final disposal is best-effort when Windows already released or denied the handle.
            }
            finally
            {
                process.Dispose();
            }
        }

        lifetimeGuard.Dispose();

        GC.SuppressFinalize(this);
    }

    private static void StopFailedStart(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
            }
        }
        catch (Exception error) when (error is InvalidOperationException or Win32Exception)
        {
            // Preserve the original attachment failure.
        }
        finally
        {
            process.Dispose();
        }
    }
}
