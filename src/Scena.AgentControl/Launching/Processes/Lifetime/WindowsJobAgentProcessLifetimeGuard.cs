using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Scena.AgentControl.Launching.Processes.Lifetime;

public sealed class WindowsJobAgentProcessLifetimeGuard : IAgentProcessLifetimeGuard
{
    private readonly SafeFileHandle _job = CreateConfiguredJob();
    private bool _disposed;

    public void Attach(Process process)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(process);

        if (!JobObjectNativeMethods.AssignProcessToJobObject(_job, process.Handle))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The Scena agent could not be attached to the desktop lifetime job.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _job.Dispose();
        GC.SuppressFinalize(this);
    }

    private static SafeFileHandle CreateConfiguredJob()
    {
        SafeFileHandle job = JobObjectNativeMethods.CreateJobObject(0, null);
        if (job.IsInvalid)
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "The Scena agent lifetime job could not be created.");
        }

        JobObjectNativeMethods.JobObjectExtendedLimitInformation information = new();
        information.BasicLimitInformation.LimitFlags = JobObjectNativeMethods.KillOnJobClose;
        uint informationLength = checked((uint)Marshal.SizeOf<JobObjectNativeMethods.JobObjectExtendedLimitInformation>());
        if (JobObjectNativeMethods.SetInformationJobObject(
                job,
                JobObjectNativeMethods.ExtendedLimitInformation,
                ref information,
                informationLength))
        {
            return job;
        }

        int error = Marshal.GetLastWin32Error();
        job.Dispose();
        throw new Win32Exception(error, "The Scena agent lifetime job could not be configured.");
    }
}
