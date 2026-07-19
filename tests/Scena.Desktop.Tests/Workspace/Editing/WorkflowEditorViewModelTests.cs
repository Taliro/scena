using Scena.Desktop.Discovery;
using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Workspace.Editing;
using Scena.Desktop.Tests.Localization;
using Scena.Workflows.Model;
using Scena.Workflows.Interventions;
using Scena.Workflows.Naming;
using Scena.Workflows.Placement;

namespace Scena.Desktop.Tests.Workspace.Editing;

public sealed class WorkflowEditorViewModelTests
{
    [Fact]
    public void FirstApplicationUsesTheChosenMonitorAndEntireVerticalLayout()
    {
        WorkflowEditorViewModel editor = CreateEditor();

        WorkflowRoleEditorViewModel role = editor.AddObservedWindow(Window("Editor", 1), "secondary");

        Assert.Equal("secondary", role.Monitor);
        Assert.Equal("rows", role.Slot);
        Assert.Equal(SplitOrientation.Vertical, role.Orientation);
        Assert.Equal(1D, role.Weight);
    }

    [Fact]
    public void AddingAnotherApplicationCreatesAnEqualVerticalSplit()
    {
        WorkflowEditorViewModel editor = CreateEditor();
        WorkflowRoleEditorViewModel first = editor.AddObservedWindow(Window("Editor", 1), "primary");
        first.Orientation = SplitOrientation.Horizontal;
        first.Weight = 3D;

        WorkflowRoleEditorViewModel second = editor.AddObservedWindow(Window("Browser", 2), "primary");

        Assert.All([first, second], role => Assert.Equal(SplitOrientation.Vertical, role.Orientation));
        Assert.All([first, second], role => Assert.Equal("rows", role.Slot));
        Assert.All([first, second], role => Assert.Equal(1D, role.Weight));
    }

    [Fact]
    public void TransientEmptyMonitorSelectionDoesNotInvalidateTheRole()
    {
        WorkflowEditorViewModel editor = CreateEditor();
        WorkflowRoleEditorViewModel role = editor.AddObservedWindow(Window("Editor", 1), "secondary");

        role.Monitor = null!;

        Assert.Equal("secondary", role.Monitor);
        Assert.Single(editor.Build().Roles);
    }

    [Fact]
    public void SaveValidationExplainsWhichInterventionNeedsAShortcut()
    {
        WorkflowEditorViewModel editor = CreateEditor();
        WorkflowRoleEditorViewModel role = editor.AddObservedWindow(Window("Discord", 1), "primary");
        role.IsIntervention = true;
        role.Shortcut = string.Empty;

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(editor.Build);

        Assert.Contains("Discord", error.Message, StringComparison.Ordinal);
        Assert.Contains("raccourci", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CapturedWorkspaceShortcutIsBuiltIntoTheWorkspace()
    {
        WorkflowEditorViewModel editor = CreateEditor();
        editor.Shortcut = "Ctrl+Alt+W";

        Workflow workspace = editor.Build();

        Assert.Equal(
            new KeyboardShortcut(ShortcutModifiers.Control | ShortcutModifiers.Alt, "W"),
            workspace.Shortcut);
    }

    private static WorkflowEditorViewModel CreateEditor() => new(
        Workflow.Create(new WorkflowName("Test workspace")),
        new KeyboardShortcutParser(),
        new EmptyProgramIconProvider(),
        TestTextLocalizer.Instance);

    private static ObservedWindowViewModel Window(string title, uint processId) => new(
        processId.ToString(System.Globalization.CultureInfo.InvariantCulture),
        title,
        "TestWindow",
        $@"C:\Apps\{title}.exe",
        processId,
        _ => Task.CompletedTask);

    private sealed class EmptyProgramIconProvider : IProgramIconProvider
    {
        public object? GetIcon(string? executablePath) => null;
    }
}
