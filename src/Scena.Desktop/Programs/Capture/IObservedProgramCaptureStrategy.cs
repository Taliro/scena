using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.Programs.Capture;

public interface IObservedProgramCaptureStrategy
{
    ObservedProgramCapture? TryCapture(WindowSnapshot window);
}
