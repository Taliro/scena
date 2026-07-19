using Microsoft.Win32;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Settings.Startup;

public sealed class WindowsStartupRegistration(ITextLocalizer text) : IStartupRegistration
{
    private const string RegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Scena";

    public bool IsEnabled()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RegistryPath, writable: false);
        return key?.GetValue(ValueName) is string value && !string.IsNullOrWhiteSpace(value);
    }

    public void SetEnabled(bool enabled)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath, writable: true);
        if (!enabled)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            return;
        }

        string executable = Environment.ProcessPath
            ?? throw new InvalidOperationException(text["ScenaPathUnavailable"]);
        key.SetValue(ValueName, $"\"{executable}\"");
    }
}
