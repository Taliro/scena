using Scena.AgentControl.Snapshots;
using Scena.Desktop.WorkflowExecution.Matching;
using Scena.Workflows.Identity;
using Scena.Workflows.Matching;
using Scena.Workflows.Programs;

namespace Scena.Desktop.Tests.WorkflowExecution;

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
}
