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
            return TryResolve(resources, key, out object? value) && value is string text
                ? text
                : throw new KeyNotFoundException($"The localized text '{key}' is missing.");
        }
    }

    public string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, this[key], arguments);

    private static bool TryResolve(ResourceDictionary dictionary, string key, out object? value)
    {
        if (dictionary.TryGetValue(key, out value))
        {
            return true;
        }

        foreach (ResourceDictionary mergedDictionary in dictionary.MergedDictionaries)
        {
            if (TryResolve(mergedDictionary, key, out value))
            {
                return true;
            }
        }

        value = null;
        return false;
    }
}
