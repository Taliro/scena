namespace Scena.Desktop.Updates.Installation;

public sealed class InnoSetupInstallationDetector : IInstallationDetector
{
    public bool IsInstalled => File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));
}
