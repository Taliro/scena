using Scena.Workspaces.Programs;
using Scena.Workspaces.Repository.Documents.Details;

namespace Scena.Workspaces.Repository.Documents;

internal sealed record ProgramDocument(
    string Id,
    string DisplayName,
    string LaunchTarget,
    ProgramOrigin Origin,
    ProgramLaunchKind LaunchKind,
    string? ExecutablePath,
    WindowMatchDocument? WindowMatch);
