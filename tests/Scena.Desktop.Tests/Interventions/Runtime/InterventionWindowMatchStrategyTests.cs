using Scena.AgentControl.Snapshots;
using Scena.Desktop.Interventions.Runtime.Matching;
using Scena.Desktop.WorkspaceExecution.Matching;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Tests.Interventions.Runtime;

public sealed class InterventionWindowMatchStrategyTests
{
    [Fact]
    public void FallsBackToTheExecutableWhenAnObservedWindowTitleHasChanged()
    {
        const string Executable = @"C:\Apps\Discord.exe";
        ProgramReference program = new(
            new ProgramId("discord"),
            "Discord",
            Executable,
            ProgramOrigin.Observed,
            executablePath: Executable,
            windowMatch: new WindowMatchCriteria("Chrome_WidgetWin_1", "Ancien salon Discord"));
        WindowSnapshot[] windows =
        [
            Window("discord-main", Executable, "Nouveau salon Discord"),
            Window("discord-popout", Executable, "Discord Popout"),
        ];
        InterventionWindowMatchStrategy strategy = new(new ProgramWindowMatchStrategy());

        WindowSnapshot? match = strategy.FindMatch(program, windows, new HashSet<string>());

        Assert.Equal("discord-main", match?.Handle);
    }

    [Fact]
    public void MatchesAUpdatedSquirrelExecutableWhenTheStoredVersionIsStale()
    {
        const string StoredExecutable = @"C:\Users\User\AppData\Local\Discord\app-1.0.9246\Discord.exe";
        const string CurrentExecutable = @"C:\Users\User\AppData\Local\Discord\app-1.0.9248\Discord.exe";
        ProgramReference program = new(
            new ProgramId("discord"),
            "Discord",
            StoredExecutable,
            ProgramOrigin.Observed,
            executablePath: StoredExecutable,
            windowMatch: new WindowMatchCriteria("Chrome_WidgetWin_1", "Ancien titre"));
        WindowSnapshot currentWindow = Window("discord-main", CurrentExecutable, "Nouveau titre");
        InterventionWindowMatchStrategy strategy = new(new ProgramWindowMatchStrategy());

        WindowSnapshot? match = strategy.FindMatch(program, [currentWindow], new HashSet<string>());

        Assert.Same(currentWindow, match);
    }

    private static WindowSnapshot Window(string handle, string executable, string title) => new(
        handle,
        1,
        executable,
        title,
        "Chrome_WidgetWin_1",
        new WindowBounds(0, 0, 100, 100),
        true);
}
