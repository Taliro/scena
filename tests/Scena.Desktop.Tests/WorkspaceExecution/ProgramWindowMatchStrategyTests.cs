using Scena.AgentControl.Snapshots;
using Scena.Desktop.Programs.Capture.Shell;
using Scena.Desktop.WorkspaceExecution.Matching;
using Scena.Workspaces.Identity;
using Scena.Workspaces.Matching;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Tests.WorkspaceExecution;

public sealed class ProgramWindowMatchStrategyTests
{
    [Fact]
    public void ExecutablePathTakesPriorityOverFallbackCriteria()
    {
        string path = Path.GetFullPath(@"C:\Apps\Editor.exe");
        ProgramReference program = new(
            new ProgramId("editor"),
            "Editor",
            path,
            ProgramOrigin.Installed,
            executablePath: path.ToUpperInvariant(),
            windowMatch: new WindowMatchCriteria(titleContains: "document"));
        WindowSnapshot fallback = Window("0x1", @"C:\Apps\Other.exe", "Document - Other", "OtherClass");
        WindowSnapshot exact = Window("0x2", path, "Document - Editor", "EditorClass");

        WindowSnapshot? match = new ProgramWindowMatchStrategy().FindMatch(
            program,
            [fallback, exact],
            new HashSet<string>());

        Assert.Same(exact, match);
    }

    [Fact]
    public void CriteriaDisambiguateWindowsSharingTheSameExecutable()
    {
        string path = Path.GetFullPath(@"C:\Apps\Idea.exe");
        ProgramReference program = new(
            new ProgramId("idea-beta"),
            "Project Beta",
            path,
            ProgramOrigin.Observed,
            executablePath: path,
            windowMatch: new WindowMatchCriteria("SunAwtFrame", "Project Beta"));
        WindowSnapshot alpha = Window("0x1", path, "Project Alpha - IntelliJ IDEA", "SunAwtFrame");
        WindowSnapshot beta = Window("0x2", path, "Project Beta - IntelliJ IDEA", "SunAwtFrame");

        WindowSnapshot? match = new ProgramWindowMatchStrategy().FindMatch(
            program,
            [alpha, beta],
            new HashSet<string>());

        Assert.Same(beta, match);
    }

    [Fact]
    public void CriteriaFallbackHonorsClassTitleAndExcludedHandles()
    {
        ProgramReference program = new(
            new ProgramId("notes"),
            "Notes",
            "notes-uri",
            ProgramOrigin.Installed,
            ProgramLaunchKind.AppUserModelId,
            windowMatch: new WindowMatchCriteria("NotesClass", "project alpha"));
        WindowSnapshot excluded = Window("0x1", "", "Project Alpha", "NotesClass");
        WindowSnapshot available = Window("0x2", "", "PROJECT ALPHA - Notes", "notesclass");

        WindowSnapshot? match = new ProgramWindowMatchStrategy().FindMatch(
            program,
            [excluded, available],
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "0X1" });

        Assert.Same(available, match);
    }

    [Fact]
    public void SingleExecutableCandidateSurvivesAChangedWindowTitle()
    {
        string path = Path.GetFullPath(@"C:\Apps\Idea.exe");
        ProgramReference program = new(
            new ProgramId("idea"),
            "Project",
            path,
            ProgramOrigin.Observed,
            executablePath: path,
            windowMatch: new WindowMatchCriteria("SunAwtFrame", "Old title"));
        WindowSnapshot renamed = Window("0x1", path, "New title - IntelliJ IDEA", "SunAwtFrame");

        WindowSnapshot? match = new ProgramWindowMatchStrategy().FindMatch(
            program,
            [renamed],
            new HashSet<string>());

        Assert.Same(renamed, match);
    }

    [Fact]
    public void StatefulShellTargetDoesNotReuseAnExplorerAtAnotherLocation()
    {
        string path = Path.GetFullPath(@"C:\Windows\explorer.exe");
        ProgramReference program = new(
            new ProgramId("game-folder"),
            "Games",
            @"C:\Game",
            ProgramOrigin.Observed,
            ProgramLaunchKind.ShellTarget,
            path,
            new WindowMatchCriteria("CabinetWClass", "Games"));
        WindowSnapshot otherFolder = Window("0x1", path, "Documents", "CabinetWClass");

        WindowSnapshot? match = new ProgramWindowMatchStrategy().FindMatch(
            program,
            [otherFolder],
            new HashSet<string>());

        Assert.Null(match);
    }

    [Fact]
    public void ExplorerStateStrategyMatchesTheActualShellDirectoryInsteadOfTheTitle()
    {
        string executable = Path.GetFullPath(@"C:\Windows\explorer.exe");
        string expected = Directory.GetCurrentDirectory();
        string other = Path.GetTempPath();
        ProgramReference program = new(
            new ProgramId("captured-folder"),
            "Folder",
            expected,
            ProgramOrigin.Observed,
            ProgramLaunchKind.ShellTarget,
            executable,
            new WindowMatchCriteria("CabinetWClass", "Identical title"));
        WindowSnapshot wrong = Window("0x1", executable, "Identical title", "CabinetWClass");
        WindowSnapshot correct = Window("0x2", executable, "Identical title", "CabinetWClass");
        FileExplorerWindowMatchStrategy strategy = new(new DictionaryLocationResolver(new Dictionary<string, string>()
        {
            [wrong.Handle] = other,
            [correct.Handle] = expected,
        }));

        WindowSnapshot? match = strategy.FindMatch(program, [wrong, correct], new HashSet<string>());

        Assert.Same(correct, match);
    }

    [Fact]
    public void AmbiguousExecutableCandidatesDoNotIgnoreTheConfiguredMatcher()
    {
        string path = Path.GetFullPath(@"C:\Apps\Browser.exe");
        ProgramReference program = new(
            new ProgramId("browser"),
            "Project tab",
            path,
            ProgramOrigin.Observed,
            executablePath: path,
            windowMatch: new WindowMatchCriteria(titleContains: "Missing project"));

        WindowSnapshot? match = new ProgramWindowMatchStrategy().FindMatch(
            program,
            [
                Window("0x1", path, "First window", "Browser"),
                Window("0x2", path, "Second window", "Browser"),
            ],
            new HashSet<string>());

        Assert.Null(match);
    }

    [Fact]
    public void ConfiguredInstalledProgramDoesNotReuseAnotherInstanceWhenItsMatcherDiffers()
    {
        string path = Path.GetFullPath(@"C:\Apps\Console.exe");
        ProgramReference program = new(
            new ProgramId("quick-notes"),
            "Quick Notes",
            path,
            ProgramOrigin.Installed,
            executablePath: path,
            windowMatch: new WindowMatchCriteria(titleContains: "Quick Notes"));
        WindowSnapshot editor = Window("0x1", path, "Editor", "ConsoleWindowClass");

        WindowSnapshot? match = new ProgramWindowMatchStrategy().FindMatch(
            program,
            [editor],
            new HashSet<string>());

        Assert.Null(match);
    }

    private static WindowSnapshot Window(string handle, string path, string title, string className) =>
        new(handle, 1, path, title, className, new WindowBounds(0, 0, 100, 100), true);

    private sealed class DictionaryLocationResolver(IReadOnlyDictionary<string, string> locations) :
        IShellWindowLocationResolver
    {
        public string? ResolveDirectory(string windowHandle) =>
            locations.TryGetValue(windowHandle, out string? location) ? location : null;
    }
}
