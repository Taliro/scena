using System.Globalization;
using Microsoft.UI.Xaml;

namespace Scena.Desktop.Localization;

public sealed class LanguageResourceLoader(ISupportedLanguageResolver languageResolver)
{
    public string Load(ResourceDictionary resources, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(culture);

        string language = languageResolver.Resolve(culture);
        resources.MergedDictionaries.Insert(0, new ResourceDictionary
        {
            Source = new Uri($"ms-appx:///Localization/Resources/{GetResourceName(language)}.xaml"),
        });
        return language;
    }

    private static string GetResourceName(string language) => language switch
    {
        SupportedLanguageResolver.French => "French",
        SupportedLanguageResolver.SimplifiedChinese => "SimplifiedChinese",
        _ => "English",
    };
}
