using System.Globalization;
using Microsoft.UI.Xaml;

namespace Scena.Desktop.Localization;

public sealed class ResourceTextLocalizer(ResourceDictionary resources) : ITextLocalizer
{
    public string this[string key]
    {
        get
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            return resources.TryGetValue(key, out object? value) && value is string text
                ? text
                : throw new KeyNotFoundException($"The localized text '{key}' is missing.");
        }
    }

    public string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, this[key], arguments);
}
