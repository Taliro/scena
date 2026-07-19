using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Scena.Desktop.Shell;

namespace Scena.Desktop.Settings.Views;

public sealed partial class SettingsView : UserControl
{
    private SceneShellViewModel? _viewModel;

    public SettingsView()
    {
        InitializeComponent();
    }

    public void Configure(SceneShellViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        DataContext = viewModel;
    }

    private void OnSettingsBackdropTapped(object sender, TappedRoutedEventArgs args) => ViewModel.Settings.Close();

    private void OnSettingsCloseClick(object sender, RoutedEventArgs args) => ViewModel.Settings.Close();

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "This is the WinUI settings event boundary.")]
    private void OnStartWithWindowsToggled(object sender, RoutedEventArgs args)
    {
        ToggleSwitch toggle = (ToggleSwitch)sender;
        try
        {
            ViewModel.Settings.SetStartWithWindows(toggle.IsOn);
        }
        catch (Exception error)
        {
            ViewModel.Status.Report(error);
        }

        toggle.IsOn = ViewModel.Settings.StartWithWindows;
    }

    private SceneShellViewModel ViewModel =>
        _viewModel ?? throw new InvalidOperationException("The settings view has not been configured.");
}
