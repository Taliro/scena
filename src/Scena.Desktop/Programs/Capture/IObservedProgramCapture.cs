using Scena.AgentControl.Snapshots;

namespace Scena.Desktop.Programs.Capture;

public interface IObservedProgramCapture
{
    ObservedProgramCapture Capture(WindowSnapshot window);
}
