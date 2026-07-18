using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Layouts.Model;
using Scena.Layouts.Split.Model;
using Scena.Layouts.Split.Resizing;
using Scena.Scenes.Model;

namespace Scena.Desktop.LayoutEditor.ViewModels;

public sealed class SplitMonitorViewModel : ObservableObject
{
    private readonly ObservableCollection<SplitPaneViewModel> _mutablePanes;
    private AdaptiveSplitLayout _layout;

    public SplitMonitorViewModel(
        AdaptiveSplitLayout layout,
        IReadOnlyDictionary<RoleId, string> paneNames)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(paneNames);

        EnsureEveryPaneHasAName(layout, paneNames);
        _layout = layout;
        _mutablePanes = new ObservableCollection<SplitPaneViewModel>(
            layout.Panes.Select(pane => new SplitPaneViewModel(pane, paneNames[pane.RoleId])));
        Panes = new ReadOnlyObservableCollection<SplitPaneViewModel>(_mutablePanes);
    }

    public AdaptiveSplitLayout Layout
    {
        get => _layout;
        private set => SetProperty(ref _layout, value);
    }

    public MonitorSlot Monitor => Layout.Monitor;

    public SplitOrientation Orientation => Layout.Orientation;

    public ReadOnlyObservableCollection<SplitPaneViewModel> Panes { get; }

    public SplitResizeResult Resize(
        ISplitResizeStrategy strategy,
        int dividerIndex,
        decimal requestedDelta)
    {
        ArgumentNullException.ThrowIfNull(strategy);

        SplitResizeResult result = strategy.Resize(Layout, dividerIndex, requestedDelta);
        Apply(result.Layout);
        return result;
    }

    private void Apply(AdaptiveSplitLayout layout)
    {
        EnsureSameStructure(layout);
        for (int index = 0; index < layout.Panes.Count; index++)
        {
            _mutablePanes[index].Apply(layout.Panes[index]);
        }

        Layout = layout;
    }

    private void EnsureSameStructure(AdaptiveSplitLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (layout.Monitor != Monitor ||
            layout.Orientation != Orientation ||
            layout.Panes.Count != Panes.Count ||
            layout.Panes.Where((pane, index) => pane.RoleId != Panes[index].RoleId).Any())
        {
            throw new ArgumentException("A resize cannot replace the monitor split structure.", nameof(layout));
        }
    }

    private static void EnsureEveryPaneHasAName(
        AdaptiveSplitLayout layout,
        IReadOnlyDictionary<RoleId, string> paneNames)
    {
        RoleId[] missingNames = layout.Panes
            .Select(pane => pane.RoleId)
            .Where(roleId => !paneNames.TryGetValue(roleId, out string? name) || string.IsNullOrWhiteSpace(name))
            .ToArray();

        if (missingNames.Length > 0)
        {
            throw new ArgumentException(
                $"Missing display names for split roles: {string.Join(", ", missingNames)}.",
                nameof(paneNames));
        }
    }
}
