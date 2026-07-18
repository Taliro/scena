using Scena.Workflows.Programs;
using Scena.Workflows.Repository.Documents.Details;

namespace Scena.Workflows.Repository.Documents;

internal sealed record ProgramDocument(
    string Id,
    string DisplayName,
    string LaunchTarget,
    ProgramOrigin Origin,
    ProgramLaunchKind LaunchKind,
    string? ExecutablePath,
    WindowMatchDocument? WindowMatch);
