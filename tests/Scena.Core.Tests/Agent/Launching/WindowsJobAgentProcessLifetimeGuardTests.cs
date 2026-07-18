using System.Diagnostics;
using Scena.AgentControl.Launching.Processes.Lifetime;

namespace Scena.Core.Tests.Agent.Launching;

public sealed class WindowsJobAgentProcessLifetimeGuardTests
{
    [Fact]
    public void DisposingGuardTerminatesAttachedProcess()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using Process process = Process.Start(new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
            Arguments = "/d /c pause",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
        }) ?? throw new InvalidOperationException("The lifetime test process could not be started.");

        try
        {
            using (WindowsJobAgentProcessLifetimeGuard guard = new())
            {
                guard.Attach(process);
            }

            Assert.True(process.WaitForExit(5000));
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }
}
