using CommunityToolkit.Mvvm.ComponentModel;
using Scena.Layouts.Split.Model;
using Scena.Scenes.Model;

namespace Scena.Desktop.LayoutEditor.ViewModels;

public sealed class SplitPaneViewModel : ObservableObject
{
    private decimal _extent;

    public SplitPaneViewModel(SplitPane pane, string displayName)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        RoleId = pane.RoleId;
        DisplayName = displayName.Trim();
        MinimumExtent = pane.MinimumExtent;
        _extent = pane.Extent;
    }

    public RoleId RoleId { get; }

    public string DisplayName { get; }

    public decimal MinimumExtent { get; }

    public decimal Extent
    {
        get => _extent;
        private set
        {
            if (!SetProperty(ref _extent, value))
            {
                return;
            }

            OnPropertyChanged(nameof(StarExtent));
            OnPropertyChanged(nameof(ExtentPercentage));
        }
    }

    public double StarExtent => decimal.ToDouble(Extent);

    public string ExtentPercentage => $"{Extent:P0}";

    internal void Apply(SplitPane pane)
    {
        ArgumentNullException.ThrowIfNull(pane);
        if (pane.RoleId != RoleId || pane.MinimumExtent != MinimumExtent)
        {
            throw new ArgumentException("A pane update must preserve its role and minimum extent.", nameof(pane));
        }

        Extent = pane.Extent;
    }
}
