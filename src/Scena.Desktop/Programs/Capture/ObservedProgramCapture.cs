using Scena.Workspaces.Matching;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Programs.Capture;

public sealed record ObservedProgramCapture(
    string LaunchTarget,
    ProgramLaunchKind LaunchKind,
    WindowMatchCriteria WindowMatch);
