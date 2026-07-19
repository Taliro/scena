using Scena.Desktop.Discovery;
using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Tests.Localization;
using Scena.Desktop.Workspaces.Editing;
using Scena.Desktop.Workspaces.Interaction;
using Scena.Workspaces.Model;
using Scena.Workspaces.Naming;

namespace Scena.Desktop.Tests.Workspaces.Interaction;

public sealed class ObservedWindowFilterTests
{
    [Fact]
    public void FilterMatchesWindowTitleAndProcessNameIgnoringCase()
    {
        ObservedWindowViewModel rider = Window("JetBrains Rider — Scena", @"C:\Apps\rider64.exe", 10);
        ObservedWindowViewModel notes = Window("Architecture", @"C:\Apps\Obsidian.exe", 20);
        ObservedWindowFilter filter = new();

        Assert.Same(rider, Assert.Single(filter.Filter([rider, notes], "SCENA")));
        Assert.Same(notes, Assert.Single(filter.Filter([rider, notes], "obsidian")));
    }

    [Fact]
    public void EmptyQueryReturnsEveryWindowOrderedByProcessThenTitle()
    {
        ObservedWindowViewModel second = Window("B", @"C:\Apps\zeta.exe", 2);
        ObservedWindowViewModel first = Window("A", @"C:\Apps\alpha.exe", 1);

        IReadOnlyList<ObservedWindowViewModel> result = new ObservedWindowFilter().Filter([second, first], string.Empty);

        Assert.Equal([first, second], result);
    }

    [Fact]
    public void SearchStateExposesExecutableFallbackWhenNothingMatches()
    {
        FakeObservedWindowSource source = new([Window("Architecture", @"C:\Apps\Obsidian.exe", 20)]);
        WorkspaceEditorInteractionViewModel interaction = new(source, new ObservedWindowFilter(), TestTextLocalizer.Instance);

        interaction.OpenApplicationPicker();
        interaction.SearchQuery = "not-installed";

        Assert.True(interaction.IsApplicationPickerOpen);
        Assert.True(interaction.HasNoSearchResults);
        Assert.Empty(interaction.SearchResults);
    }

    [Fact]
    public void ConfirmingMonitorPlacesAndSelectsThePendingApplication()
    {
        ObservedWindowViewModel window = Window("Architecture", @"C:\Apps\Obsidian.exe", 20);
        WorkspaceEditorInteractionViewModel interaction = new(
            new FakeObservedWindowSource([window]),
            new ObservedWindowFilter(),
            TestTextLocalizer.Instance);
        WorkspaceEditorViewModel editor = new(
            Workspace.Create(new WorkspaceName("Workspace")),
            new KeyboardShortcutParser(),
            new EmptyProgramIconProvider(),
            TestTextLocalizer.Instance);

        interaction.OpenApplicationPicker();
        interaction.ChooseWindow(window);
        WorkspaceRoleEditorViewModel role = interaction.ConfirmMonitor(editor, "tertiary");

        Assert.False(interaction.IsApplicationPickerOpen);
        Assert.False(interaction.IsMonitorPickerOpen);
        Assert.Same(role, interaction.SelectedRole);
        Assert.Equal("tertiary", role.Monitor);
        Assert.Single(editor.Roles);
    }

    private static ObservedWindowViewModel Window(string title, string executablePath, uint processId) =>
        new(processId.ToString(System.Globalization.CultureInfo.InvariantCulture), title, "TestWindow", executablePath, processId, _ => Task.CompletedTask);

    private sealed class FakeObservedWindowSource(IReadOnlyList<ObservedWindowViewModel> windows) : IObservedWindowSource
    {
        public event EventHandler? WindowActivated;

        public IReadOnlyList<ObservedWindowViewModel> AvailableWindows { get; } = windows;

        public Task RefreshAsync(CancellationToken cancellationToken = default)
        {
            _ = cancellationToken;
            WindowActivated?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }
    }

    private sealed class EmptyProgramIconProvider : IProgramIconProvider
    {
        public object? GetIcon(string? executablePath) => null;
    }
}
