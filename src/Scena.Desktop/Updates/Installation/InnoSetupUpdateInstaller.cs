using System.Diagnostics;

namespace Scena.Desktop.Updates.Installation;

public sealed class InnoSetupUpdateInstaller : IUpdateInstaller
{
    public void Start(string setupPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(setupPath);
        if (!File.Exists(setupPath))
        {
            throw new FileNotFoundException("The verified Scena setup is no longer available.", setupPath);
        }

        Process? process = Process.Start(new ProcessStartInfo
        {
            FileName = setupPath,
            Arguments = "/SP- /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS",
            WorkingDirectory = Path.GetDirectoryName(setupPath),
            UseShellExecute = true,
            Verb = "runas",
        });

        if (process is null)
        {
            throw new InvalidOperationException("Windows did not start the Scena update installer.");
        }
    }
}
