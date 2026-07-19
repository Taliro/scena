using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Scena.Desktop.Shell;

namespace Scena.Desktop.Workspaces.Overview.Views;

public sealed partial class WorkspaceOverviewView : UserControl
{
    public WorkspaceOverviewView()
    {
        InitializeComponent();
    }

    public event EventHandler? ApplyRequested;

    public event EventHandler? EditRequested;

    public event EventHandler? PaletteRequested;

    public void Configure(SceneShellViewModel viewModel)
    {
        DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
    }

    private void OnApplyWorkspaceClick(object sender, RoutedEventArgs args) =>
        ApplyRequested?.Invoke(this, EventArgs.Empty);

    private void OnEditWorkspaceClick(object sender, RoutedEventArgs args) =>
        EditRequested?.Invoke(this, EventArgs.Empty);

    private void OnPaletteClick(object sender, RoutedEventArgs args) =>
        PaletteRequested?.Invoke(this, EventArgs.Empty);
}
