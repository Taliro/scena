using Scena.Desktop.Discovery;
using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Workspaces.Editing;
using Scena.Desktop.Tests.Localization;
using Scena.Layouts.Presets;
using Scena.Workspaces.Model;
using Scena.Workspaces.Interventions;
using Scena.Workspaces.Naming;
using Scena.Workspaces.Placement;

namespace Scena.Desktop.Tests.Workspaces.Editing;

public sealed class WorkspaceEditorViewModelTests
{
    [Fact]
    public void FirstApplicationUsesTheChosenMonitorAndEntireVerticalLayout()
    {
        WorkspaceEditorViewModel editor = CreateEditor();

        WorkspaceRoleEditorViewModel role = editor.AddObservedWindow(Window("Editor", 1), "secondary");

        Assert.Equal("secondary", role.Monitor);
        Assert.Equal("rows", role.Slot);
        Assert.Equal(SplitOrientation.Vertical, role.Orientation);
        Assert.Equal(1D, role.Weight);
    }

    [Fact]
    public void AddingAnotherApplicationCreatesAnEqualVerticalSplit()
    {
        WorkspaceEditorViewModel editor = CreateEditor();
        WorkspaceRoleEditorViewModel first = editor.AddObservedWindow(Window("Editor", 1), "primary");
        first.Orientation = SplitOrientation.Horizontal;
        first.Weight = 3D;

        WorkspaceRoleEditorViewModel second = editor.AddObservedWindow(Window("Browser", 2), "primary");

        Assert.All([first, second], role => Assert.Equal(SplitOrientation.Vertical, role.Orientation));
        Assert.All([first, second], role => Assert.Equal("rows", role.Slot));
        Assert.All([first, second], role => Assert.Equal(1D, role.Weight));
    }

    [Fact]
    public void TransientEmptyMonitorSelectionDoesNotInvalidateTheRole()
    {
        WorkspaceEditorViewModel editor = CreateEditor();
        WorkspaceRoleEditorViewModel role = editor.AddObservedWindow(Window("Editor", 1), "secondary");

        role.Monitor = null!;

        Assert.Equal("secondary", role.Monitor);
        Assert.Single(editor.Build().Roles);
    }

    [Fact]
    public void ScreenOrganizationUpdatesEveryApplicationOnThatScreenOnly()
    {
        WorkspaceEditorViewModel editor = CreateEditor();
        WorkspaceRoleEditorViewModel first = editor.AddObservedWindow(Window("Editor", 1), "primary");
        WorkspaceRoleEditorViewModel second = editor.AddObservedWindow(Window("Browser", 2), "primary");
        WorkspaceRoleEditorViewModel otherScreen = editor.AddObservedWindow(Window("Notes", 3), "secondary");

        editor.ApplyLayoutPreset("primary", LayoutPresetKind.Columns);

        Assert.All([first, second], role =>
        {
            Assert.Equal("columns", role.Slot);
            Assert.Equal(SplitOrientation.Horizontal, role.Orientation);
        });
        Assert.Equal("rows", otherScreen.Slot);
        Assert.Equal(SplitOrientation.Vertical, otherScreen.Orientation);
    }

    [Fact]
    public void SaveValidationExplainsWhichInterventionNeedsAShortcut()
    {
        WorkspaceEditorViewModel editor = CreateEditor();
        WorkspaceRoleEditorViewModel role = editor.AddObservedWindow(Window("Discord", 1), "primary");
        role.IsIntervention = true;
        role.Shortcut = string.Empty;

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(editor.Build);

        Assert.Contains("Discord", error.Message, StringComparison.Ordinal);
        Assert.Contains("raccourci", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CapturedWorkspaceShortcutIsBuiltIntoTheWorkspace()
    {
        WorkspaceEditorViewModel editor = CreateEditor();
        editor.Shortcut = "Ctrl+Alt+W";

        Workspace workspace = editor.Build();

        Assert.Equal(
            new KeyboardShortcut(ShortcutModifiers.Control | ShortcutModifiers.Alt, "W"),
            workspace.Shortcut);
    }

    private static WorkspaceEditorViewModel CreateEditor() => new(
        Workspace.Create(new WorkspaceName("Test workspace")),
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
