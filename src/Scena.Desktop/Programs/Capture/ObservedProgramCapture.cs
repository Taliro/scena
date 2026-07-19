using Scena.Workflows.Matching;
using Scena.Workflows.Programs;

namespace Scena.Desktop.Programs.Capture;

public sealed record ObservedProgramCapture(
    string LaunchTarget,
    ProgramLaunchKind LaunchKind,
    WindowMatchCriteria WindowMatch);
