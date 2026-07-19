using Scena.AgentControl.Snapshots;
using Scena.Desktop.Programs.Capture;
using Scena.Desktop.Programs.Capture.Shell;
using Scena.Desktop.Programs.Capture.Strategies;
using Scena.Workspaces.Programs;

namespace Scena.Desktop.Tests.Programs.Capture;

public sealed class ObservedProgramCaptureTests
{
    [Fact]
    public void ExplorerCaptureUsesTheCurrentDirectoryAsAShellLaunchTarget()
    {
        string directory = Directory.GetCurrentDirectory();
        WindowSnapshot window = Window("0x42", @"C:\Windows\explorer.exe", "Project", "CabinetWClass");
        CompositeObservedProgramCapture capture = new(
            [new FileExplorerProgramCaptureStrategy(new FixedLocationResolver(directory))]);

        ObservedProgramCapture result = capture.Capture(window);

        Assert.Equal(directory, result.LaunchTarget);
        Assert.Equal(ProgramLaunchKind.ShellTarget, result.LaunchKind);
        Assert.Equal("CabinetWClass", result.WindowMatch.WindowClass);
        Assert.Equal("Project", result.WindowMatch.TitleContains);
    }

    [Fact]
    public void UnsupportedApplicationsFallBackToTheirExecutableAndWindowIdentity()
    {
        WindowSnapshot window = Window("0x12", @"C:\Apps\Editor.exe", "Project", "EditorClass");
        CompositeObservedProgramCapture capture = new([]);

        ObservedProgramCapture result = capture.Capture(window);

        Assert.Equal(window.ExecutablePath, result.LaunchTarget);
        Assert.Equal(ProgramLaunchKind.Executable, result.LaunchKind);
        Assert.Equal("EditorClass", result.WindowMatch.WindowClass);
        Assert.Equal("Project", result.WindowMatch.TitleContains);
    }

    private static WindowSnapshot Window(string handle, string path, string title, string className) =>
        new(handle, 1, path, title, className, new WindowBounds(0, 0, 100, 100), true);

    private sealed class FixedLocationResolver(string directory) : IShellWindowLocationResolver
    {
        public string? ResolveDirectory(string windowHandle) => directory;
    }
}
