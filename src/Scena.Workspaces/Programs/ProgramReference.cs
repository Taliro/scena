using Scena.Workspaces.Identity;
using Scena.Workspaces.Matching;

namespace Scena.Workspaces.Programs;

public sealed record ProgramReference
{
    public ProgramReference(
        ProgramId id,
        string displayName,
        string launchTarget,
        ProgramOrigin origin,
        ProgramLaunchKind launchKind = ProgramLaunchKind.Executable,
        string? executablePath = null,
        WindowMatchCriteria? windowMatch = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(launchTarget);

        Id = id;
        DisplayName = displayName.Trim();
        LaunchTarget = launchTarget.Trim();
        Origin = origin;
        LaunchKind = launchKind;
        ExecutablePath = NormalizeExecutablePath(executablePath, launchKind, LaunchTarget);
        WindowMatch = windowMatch;
    }

    public ProgramId Id { get; }

    public string DisplayName { get; }

    public string LaunchTarget { get; }

    public ProgramOrigin Origin { get; }

    public ProgramLaunchKind LaunchKind { get; }

    public string? ExecutablePath { get; }

    public WindowMatchCriteria? WindowMatch { get; }

    private static string? NormalizeExecutablePath(
        string? executablePath,
        ProgramLaunchKind launchKind,
        string launchTarget)
    {
        string? normalized = string.IsNullOrWhiteSpace(executablePath) ? null : executablePath.Trim();
        return normalized ?? (launchKind is ProgramLaunchKind.Executable ? launchTarget : null);
    }
}
