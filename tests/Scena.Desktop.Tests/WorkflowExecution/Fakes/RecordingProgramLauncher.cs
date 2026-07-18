using Scena.Desktop.Programs.Launching;

namespace Scena.Desktop.Tests.WorkflowExecution.Fakes;

internal sealed class RecordingProgramLauncher : IProgramLauncher
{
    public List<string> Targets { get; } = [];

    public void Launch(string target) => Targets.Add(target);
}
