using Microsoft.UI.Xaml.Controls;
using System.Globalization;
using Scena.Desktop.Localization;
using Scena.Desktop.Shell;
using Scena.Desktop.Updates.Model;

namespace Scena.Desktop.Updates.Prompt;

public sealed class ContentDialogUpdateConsentPrompt(MainWindow window, ITextLocalizer text)
    : IUpdateConsentPrompt
{
    public async Task<bool> RequestAsync(UpdateRelease release)
    {
        ContentDialog dialog = new()
        {
            XamlRoot = window.Content.XamlRoot,
            Title = text["UpdateAvailableTitle"],
            Content = string.Format(
                CultureInfo.CurrentCulture,
                text["UpdateAvailableMessageFormat"],
                release.Version),
            PrimaryButtonText = text["InstallUpdate"],
            CloseButtonText = text["UpdateLater"],
            DefaultButton = ContentDialogButton.Primary,
        };

        ContentDialogResult result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary;
    }
}
