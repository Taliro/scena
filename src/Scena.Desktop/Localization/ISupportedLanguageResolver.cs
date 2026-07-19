using System.Globalization;

namespace Scena.Desktop.Localization;

public interface ISupportedLanguageResolver
{
    string Resolve(CultureInfo culture);
}
