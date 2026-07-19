using System.Globalization;

namespace Scena.Desktop.Localization;

public sealed class SupportedLanguageResolver : ISupportedLanguageResolver
{
    public const string English = "en-US";
    public const string French = "fr-FR";
    public const string SimplifiedChinese = "zh-Hans";

    public string Resolve(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        string language = culture.Name;
        if (language.StartsWith("fr", StringComparison.OrdinalIgnoreCase))
        {
            return French;
        }

        if (language.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase) ||
            language.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) ||
            language.Equals("zh-SG", StringComparison.OrdinalIgnoreCase) ||
            language.Equals("zh-MY", StringComparison.OrdinalIgnoreCase))
        {
            return SimplifiedChinese;
        }

        return English;
    }
}
